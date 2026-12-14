using System.Text;
using GhaylInsight.Modules.Insight.Contracts.Authorization;
using GhaylInsight.Modules.Organizations.Contracts;
using System.Text.Json;
using Finbuckle.MultiTenant.Abstractions;
using GhaylInsight.Framework.Core.Context;
using GhaylInsight.Framework.Shared.Multitenancy;
using GhaylInsight.Modules.Insight.Contracts.v1;
using GhaylInsight.Modules.Insight.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GhaylInsight.Modules.Insight.Features.v1;

internal static class Records
{
    internal static bool Allowed(string? tenant, string? claim, Guid actor) =>
        actor != Guid.Empty && !string.IsNullOrWhiteSpace(tenant) &&
        string.Equals(tenant, claim, StringComparison.Ordinal) &&
        !string.Equals(tenant, "root", StringComparison.OrdinalIgnoreCase);

    // Same database, key and transaction lifetime as Organizations.OrganizationWriter.
    // Read committed ensures scope reads after a queued revocation see its committed grants.
    internal static Task LockScopeAsync(InsightDbContext db, string tenant, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({tenant}, 4104))", ct);

    internal static Document Read(Entry entry) =>
        JsonSerializer.Deserialize<Document>(entry.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidDataException();

    private static IQueryable<Entry> Visible(InsightDbContext db, string tenant, Guid actor, Guid[] units) =>
        db.Entries.AsNoTracking().Where(x => x.TenantId == tenant &&
            (x.OwnerId == actor || x.Shared) &&
            units.Contains(x.UnitId));

    internal static void Log(InsightDbContext db, Entry row, Guid actor, string action) =>
        db.Add(new ReportEvent
        {
            TenantId = row.TenantId, RecordId = row.Id, ActorId = actor, Action = action,
            Snapshot = action is "save" or "refresh" or "pause" or "scheduled" ? row.Payload : null,
            At = TimeProvider.System.GetUtcNow(), Version = row.Version, Shared = row.Shared
        });

    internal static async Task<IResult> ListAsync(InsightDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, IOrganizationParticipants organizations,
        Feed feed, Guid? reportId, CancellationToken ct, int page = 1)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        var actor = user.GetUserId();
        if (!Allowed(tenant, user.GetTenant(), actor))
            return Results.Forbid();
        if (page is < 1 or > 100000) return Results.BadRequest();
        var units = await organizations.ListActiveUnitsAsync(InsightPermissions.View, ct).ConfigureAwait(false);
        var rows = await Visible(db, tenant!, actor, units.Select(u => u.Id).ToArray())
            .Where(x => reportId == null || x.Id == reportId)
            .OrderBy(x => x.Code).ThenBy(x => x.Id).Skip((page - 1) * 20).Take(21).ToListAsync(ct).ConfigureAwait(false);
        var ids = rows.Take(20).Select(x => x.Id).ToArray();
        var history = await db.Set<ReportEvent>().AsNoTracking()
            .Where(x => x.TenantId == tenant && ids.Contains(x.RecordId) && x.Action != "export" && x.Action != "share")
            .GroupBy(x => x.RecordId).Select(g => new { Id = g.Key, Events = g.OrderByDescending(x => x.Version).ThenByDescending(x => x.At)
                .Take(10).Select(e => new { e.Version, e.At, e.Action, e.Shared, e.ActorId }).ToArray() })
            .ToListAsync(ct).ConfigureAwait(false);
        return Results.Ok(new
        {
            feedEnabled = feed.Enabled, units, metrics = Rules.Metrics, more = rows.Count > 20,
            today = Rules.Today(TimeProvider.System.GetUtcNow()),
            items = rows.Take(20).Select(x => new
            {
                x.Id, x.Code, x.UnitId, x.Shared, x.Version, owned = x.OwnerId == actor, data = Read(x) with { Days = [] },
                refreshFailed = history.Where(g => g.Id == x.Id).SelectMany(g => g.Events)
                    .OrderByDescending(e => e.Version).ThenByDescending(e => e.At).FirstOrDefault()?.Action.StartsWith("invalid", StringComparison.Ordinal) == true,
                history = history.Where(g => x.OwnerId == actor && g.Id == x.Id).SelectMany(g => g.Events).OrderByDescending(e => e.At)
                    .Select(e => new
                    {
                        e.Version, e.At, e.ActorId, e.Shared,
                        action = e.Action.StartsWith("invalid:", StringComparison.Ordinal) ? "invalid" : e.Action,
                        reason = e.Action.StartsWith("invalid:", StringComparison.Ordinal) ? e.Action[8..] : null
                    }).ToArray()
            }).ToArray()
        });
    }

    internal static async Task<IResult> SnapshotAsync(Guid id, int revision, DateOnly? from, DateOnly? until,
        string? region, InsightDbContext db, ICurrentUser user, IMultiTenantContextAccessor<AppTenantInfo> accessor,
        IOrganizationParticipants organizations, CancellationToken ct)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        var actor = user.GetUserId();
        if (!Allowed(tenant, user.GetTenant(), actor))
            return Results.Forbid();
        var units = await organizations.ListActiveUnitsAsync(InsightPermissions.View, ct).ConfigureAwait(false);
        var row = await Visible(db, tenant!, actor, units.Select(u => u.Id).ToArray())
            .SingleOrDefaultAsync(x => x.Id == id, ct).ConfigureAwait(false);
        if (row is null) return Results.NotFound();
        var data = Read(row);
        if (revision != row.Version)
        {
            if (row.OwnerId != actor) return Results.NotFound();
            var snapshot = await db.Set<ReportEvent>().Where(e => e.RecordId == id && e.TenantId == tenant &&
                e.Version == revision && e.Snapshot != null).Select(e => e.Snapshot).SingleOrDefaultAsync(ct).ConfigureAwait(false);
            if (snapshot is null) return Results.NotFound();
            data = JsonSerializer.Deserialize<Document>(snapshot, JsonSerializerOptions.Web)!;
        }
        if ((from ?? data.From) >= (until ?? data.Until) || region?.Length > 160) return Results.BadRequest();
        return Results.Ok(Rules.Filter(data, from ?? data.From, until ?? data.Until, region ?? data.Region) with { Days = [] });
    }

    internal static async Task<IResult> ExportAsync(Guid id, int revision, string? region, DateOnly? from, DateOnly? until,
        InsightDbContext db, ICurrentUser user, IMultiTenantContextAccessor<AppTenantInfo> accessor,
        IOrganizationParticipants organizations, CancellationToken ct)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        var actor = user.GetUserId();
        if (!Allowed(tenant, user.GetTenant(), actor))
            return Results.Forbid();
        await using var transaction = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        await LockScopeAsync(db, tenant!, ct).ConfigureAwait(false);
        var units = await organizations.ListActiveUnitsAsync(InsightPermissions.View, ct).ConfigureAwait(false);
        var row = await Visible(db, tenant!, actor, units.Select(u => u.Id).ToArray())
            .SingleOrDefaultAsync(x => x.Id == id, ct).ConfigureAwait(false);
        if (row is null) return Results.NotFound();
        if (revision != row.Version) return Results.Conflict();
        var data = Read(row);
        if ((from ?? data.From) >= (until ?? data.Until) || region?.Length > 160) return Results.BadRequest();
        var csv = Rules.Csv(Rules.Filter(data, from ?? data.From, until ?? data.Until, region ?? data.Region));
        Log(db, row, actor, "export");
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Results.File(Encoding.UTF8.GetBytes(csv), "text/csv; charset=utf-8", $"insight-{row.Code}.csv");
    }

    internal static async Task<IResult> SaveAsync(Change request, Feed feed, IOrganizationParticipants organizations, InsightDbContext db, ICurrentUser user,
        IMultiTenantContextAccessor<AppTenantInfo> accessor, CancellationToken ct)
    {
        var tenant = accessor.MultiTenantContext.TenantInfo?.Id;
        var actor = user.GetUserId();
        if (!Allowed(tenant, user.GetTenant(), actor))
            return Results.Forbid();
        var code = Rules.Normalize(request.Code);
        if (code is null || request.Version < 0) return Results.BadRequest();

        await using var transaction = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
        await LockScopeAsync(db, tenant!, ct).ConfigureAwait(false);
        if (request.UnitId is not Guid unit ||
            (!await organizations.IsActiveUnitAsync(unit, ct).ConfigureAwait(false) ||
             !await organizations.HasScopeAsync(actor, unit, InsightPermissions.View, ct).ConfigureAwait(false) ||
             !await organizations.HasScopeAsync(actor, unit, InsightPermissions.Manage, ct).ConfigureAwait(false)))
            return Results.Forbid();
        var row = await db.Entries.SingleOrDefaultAsync(x => x.TenantId == tenant && x.OwnerId == actor && x.Code == code, ct)
            .ConfigureAwait(false);
        if ((row?.Version ?? 0) != request.Version) return Results.Conflict();
        if (row is not null && row.UnitId != request.UnitId) return Results.Conflict();
        var prior = row is null ? null : Read(row);
        var failure = "definition";
        var now = TimeProvider.System.GetUtcNow();
        Document? next;
        if (request.Feed)
        {
            if (row?.Shared == true) return Results.Conflict();
            var reviewed = (await feed.LoadAsync(tenant!, unit, prior, request, actor, now, ct).ConfigureAwait(false)).Report;
            if (reviewed is null) return Results.UnprocessableEntity();
            if (request.Approval is null)
                return Results.Ok(reviewed with { Data = reviewed.Data with { Days = [] } });
            if (request.Approval != reviewed.Approval) return Results.Conflict();
            next = reviewed.Data;
        }
        else if (request.Action == "pause" && prior?.Feed is { } schedule && !request.Shared)
        {
            next = prior with { Feed = schedule with { IntervalHours = 0, NextAt = null } };
        }
        else
        {
            if (prior?.Feed?.IntervalHours > 0) return Results.Conflict();
            next = request.Action == "share" && row is not null && request.Text is null
                ? prior : Rules.Apply(prior, request, actor, now, out failure);
        }
        if (next is null)
        {
            if (row is not null && request.Action == "refresh")
            {
                Log(db, row, actor, "invalid:" + failure);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await transaction.CommitAsync(ct).ConfigureAwait(false);
            }
            return Results.UnprocessableEntity();
        }
        var payload = JsonSerializer.Serialize(next, JsonSerializerOptions.Web);
        if (row is null)
        {
            row = new Entry { TenantId = tenant!, OwnerId = actor, UnitId = unit,
                Code = code, Version = 1, Payload = payload };
            db.Entries.Add(row);
        }
        else
        {
            row.Payload = payload;
            row.Version++;
        }

        row.Shared = request.Shared;
        Log(db, row, actor, request.Action);
        try
        {
            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
            return Results.Ok(new { row.Id, code, row.Version });
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict();
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Results.Conflict();
        }
    }
}
