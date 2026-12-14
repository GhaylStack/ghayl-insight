using System.Text.Json;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylInsight.Framework.Shared.Multitenancy;
using GhaylInsight.Modules.Insight.Contracts.Authorization;
using GhaylInsight.Modules.Insight.Contracts.v1;
using GhaylInsight.Modules.Insight.Data;
using GhaylInsight.Modules.Organizations.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GhaylInsight.Modules.Insight.Features.v1;

internal sealed class ScheduleWorker(IServiceScopeFactory scopes, Feed feed, ILogger<ScheduleWorker> logger) : BackgroundService
{
    // Provider exceptions can include paths, raw values or connection details.
    private void Warn(string scope, string? key, Exception error) =>
        logger.LogWarning("Insight deferred {Scope} {Key} ({Reason})", scope, key, error.GetType().Name);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
        {
            if (!feed.Enabled) continue;
            try
            {
                await using var lookup = scopes.CreateAsyncScope();
                var store = lookup.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>();
                var tenants = (await store.GetAllAsync().ConfigureAwait(false)).ToArray();
                foreach (var tenant in tenants)
                {
                    if (!tenant.IsActive || tenant.ValidUpto <= TimeProvider.System.GetUtcNow().UtcDateTime ||
                        string.IsNullOrWhiteSpace(tenant.Id) || tenant.Id.Equals("root", StringComparison.OrdinalIgnoreCase)) continue;
                    try
                    {
                        await ScanAsync(tenant, TimeProvider.System.GetUtcNow(), stoppingToken).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                    {
                        Warn("scan", tenant.Id, ex);
                    }
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                Warn("tenants", null, ex);
            }
        }
    }

    internal async Task ScanAsync(AppTenantInfo tenant, DateTimeOffset now, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var setter = services.GetRequiredService<IMultiTenantContextSetter>();
        var previous = services.GetRequiredService<IMultiTenantContextAccessor<AppTenantInfo>>().MultiTenantContext;
        try
        {
            setter.MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var db = services.GetRequiredService<InsightDbContext>();
            var duty = services.GetRequiredService<IOrganizationDuty>();
            var ids = db.Database.SqlQuery<Guid>($"""
                SELECT "Id" AS "Value" FROM insight."Records"
                WHERE "TenantId" = {tenant.Id} AND NOT "Shared"
                  AND ("Payload"->'feed'->>'nextAt')::timestamptz <= {now}
                ORDER BY ("Payload"->'feed'->>'nextAt')::timestamptz, "Id" LIMIT 40
                """);
            // The scan is only a hint. Serialize each candidate with unit writers, pauses and
            // competing schedulers, then reload its version and due time before authorization.
            foreach (var id in await ids.ToArrayAsync(ct).ConfigureAwait(false))
            {
                await using var transaction = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
                await Records.LockScopeAsync(db, tenant.Id!, ct).ConfigureAwait(false);
                var row = await db.Entries.SingleOrDefaultAsync(e => e.Id == id && e.TenantId == tenant.Id && !e.Shared, ct)
                    .ConfigureAwait(false);
                if (row is null) continue;
                var prior = Records.Read(row);
                if (prior.Feed is not { IntervalHours: > 0, NextAt: { } due } schedule || due > now) continue;
                Document next;
                try
                {
                    next = await RefreshAsync(row, prior, schedule, duty, now, ct).ConfigureAwait(false);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    Warn("report", row.Id.ToString(), ex);
                    next = Failed(prior, schedule, now, "unavailable");
                }

                row.Payload = JsonSerializer.Serialize(next, JsonSerializerOptions.Web);
                row.Version++;
                Records.Log(db, row, row.OwnerId, next.Feed!.Fault is { } fault ? "invalid:" + fault : "scheduled");
                try
                {
                    await db.SaveChangesAsync(ct).ConfigureAwait(false);
                    await transaction.CommitAsync(ct).ConfigureAwait(false);
                }
                catch (DbUpdateConcurrencyException)
                {
                    db.ChangeTracker.Clear();
                }
            }
        }
        finally
        {
            setter.MultiTenantContext = previous;
        }
    }

    private async Task<Document> RefreshAsync(Entry row, Document prior, FeedReceipt schedule, IOrganizationDuty duty,
        DateTimeOffset now, CancellationToken ct)
    {
        if (!await duty.HasJobScopeAsync(row.TenantId, row.OwnerId, row.UnitId, InsightPermissions.View, ct).ConfigureAwait(false)
            || !await duty.HasJobScopeAsync(row.TenantId, row.OwnerId, row.UnitId, InsightPermissions.Manage, ct).ConfigureAwait(false))
            return Failed(prior, schedule, now, "denied");
        var change = new Change(row.Code, row.Version, "refresh", From: prior.From, Until: prior.Until,
            Metric: prior.Metric, Dimension: prior.Dimension, UnitId: row.UnitId, Region: prior.Region,
            Note: prior.Note, Feed: true, IntervalHours: schedule.IntervalHours);
        var read = await feed.LoadAsync(row.TenantId, row.UnitId, prior, change, row.OwnerId, now, ct,
            schedule.MappingHash).ConfigureAwait(false);
        return Resolve(prior, schedule, read, now);
    }

    internal static Document Resolve(Document prior, FeedReceipt schedule, FeedRead read, DateTimeOffset now)
    {
        if (read.MappingRejected) return Failed(prior, schedule, now, "mapping");
        var reviewed = read.Report;
        if (reviewed?.Data.Feed is not { } current) return Failed(prior, schedule, now, "unavailable");
        if (current.MappingHash != schedule.MappingHash) return Failed(prior, schedule, now, "mapping");
        return reviewed.Data with { Feed = current with { ReviewedAt = schedule.ReviewedAt, Automatic = true } };
    }

    internal static Document Failed(Document prior, FeedReceipt schedule, DateTimeOffset now, string fault)
    {
        int attempts = schedule.Attempts + 1;
        bool stop = attempts >= 3 || fault != "unavailable";
        int delay = attempts == 1 ? 5 : 15;
        return prior with { Feed = schedule with
        {
            Fault = fault, Attempts = attempts, IntervalHours = stop ? 0 : schedule.IntervalHours,
            NextAt = stop ? null : now.AddMinutes(delay)
        } };
    }
}
