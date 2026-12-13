using System.Text.Json;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylInsight.Framework.Shared.Multitenancy;
using GhaylInsight.Modules.Auditing.Contracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace GhaylInsight.Modules.Auditing.Persistence;

/// <summary>
/// Persists audit envelopes into SQL using EF Core.
/// </summary>
public sealed class SqlAuditSink : IAuditSink
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IAuditSerializer _serializer;
    private readonly ILogger<SqlAuditSink> _log;

    public SqlAuditSink(IServiceScopeFactory scopeFactory, IAuditSerializer serializer, ILogger<SqlAuditSink> log)
        => (_scopeFactory, _serializer, _log) = (scopeFactory, serializer, log);

    public async Task WriteAsync(IReadOnlyList<AuditEnvelope> batch, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (batch.Count == 0) return;

        // Process per-tenant so MultiTenantDbContext has an ambient tenant context.
        foreach (var group in batch.GroupBy(e => e.TenantId))
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var store = scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>();

            var tenantInfo = group.Key is null
                ? await store.GetAsync(MultitenancyConstants.Root.Id).ConfigureAwait(false)
                : await store.GetAsync(group.Key).ConfigureAwait(false);

            if (tenantInfo is null)
            {
                // A provisioning transaction may not have committed yet. Never acknowledge a missing tenant.
                throw new InvalidOperationException("Audit tenant has not been provisioned.");
            }

            var setter = scope.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>();
            var previous = scope.ServiceProvider.GetRequiredService<IMultiTenantContextAccessor<AppTenantInfo>>().MultiTenantContext;
            try
            {
                setter.MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenantInfo);
                var db = scope.ServiceProvider.GetRequiredService<AuditDbContext>();

                // Earlier tenant groups may have committed before a later group failed.
                // Resolve existing IDs under the same tenant filter, including root events.
                var ids = group.Select(e => e.Id).Distinct().ToArray();
                var persisted = await db.AuditRecords.AsNoTracking().Where(r => ids.Contains(r.Id))
                    .ToDictionaryAsync(r => r.Id, ct).ConfigureAwait(false);
                var candidates = group.Select(e => new AuditRecord
                {
                    Id = e.Id,
                    OccurredAtUtc = e.OccurredAtUtc,
                    ReceivedAtUtc = e.ReceivedAtUtc,
                    EventType = (int)e.EventType,
                    Severity = (byte)e.Severity,
                    TenantId = tenantInfo.Id,
                    UserId = e.UserId,
                    UserName = e.UserName,
                    TraceId = e.TraceId,
                    SpanId = e.SpanId,
                    CorrelationId = e.CorrelationId,
                    RequestId = e.RequestId,
                    Source = e.Source,
                    Tags = (long)e.Tags,
                    PayloadJson = _serializer.SerializePayload(e.Payload)
                }).ToList();

                var records = new List<AuditRecord>();
                foreach (var item in candidates)
                {
                    if (persisted.TryAdd(item.Id, item)) records.Add(item);
                    else if (!SameEvent(persisted[item.Id], item))
                        throw new InvalidDataException("Conflicting audit event ID.");
                }
                if (records.Count == 0) continue;
                db.AuditRecords.AddRange(records);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);

                if (_log.IsEnabled(LogLevel.Information))
                {
                    _log.LogInformation("Wrote {Count} audit records for tenant {TenantId}.", records.Count, tenantInfo.Id);
                }
            }
            finally
            {
                setter.MultiTenantContext = previous;
            }
        }
    }

    // PostgreSQL timestamps have microsecond precision and jsonb does not retain field order.
    private static bool SameEvent(AuditRecord x, AuditRecord y) =>
        x.OccurredAtUtc.Ticks / 10 == y.OccurredAtUtc.Ticks / 10 &&
        x.ReceivedAtUtc.Ticks / 10 == y.ReceivedAtUtc.Ticks / 10 &&
        x.TenantId == y.TenantId && x.UserId == y.UserId && x.UserName == y.UserName &&
        x.TraceId == y.TraceId && x.SpanId == y.SpanId && x.CorrelationId == y.CorrelationId &&
        x.RequestId == y.RequestId && x.Source == y.Source && x.EventType == y.EventType &&
        x.Severity == y.Severity && x.Tags == y.Tags &&
        JsonElement.DeepEquals(JsonSerializer.Deserialize<JsonElement>(x.PayloadJson),
            JsonSerializer.Deserialize<JsonElement>(y.PayloadJson));
}
