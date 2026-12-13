using GhaylInsight.Modules.Auditing.Contracts;
using Finbuckle.MultiTenant.Abstractions;
using GhaylInsight.Framework.Persistence.Context;
using GhaylInsight.Framework.Shared.Multitenancy;
using GhaylInsight.Framework.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace GhaylInsight.Modules.Insight.Data;

public sealed class InsightDbContext : BaseDbContext
{
    public const string Schema = "insight";

    public InsightDbContext(
        IMultiTenantContextAccessor<AppTenantInfo> multiTenantContextAccessor,
        DbContextOptions<InsightDbContext> options,
        IOptions<DatabaseOptions> settings,
        IHostEnvironment environment) : base(multiTenantContextAccessor, options, settings, environment) { }

    internal DbSet<Entry> Entries => Set<Entry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);
        var entry = modelBuilder.Entity<Entry>();
        entry.ToTable("Records");
        entry.HasKey(row => row.Id);
        entry.Property(row => row.Code).HasMaxLength(64);
        entry.Property(row => row.Version).IsConcurrencyToken();
        entry.Property(row => row.Payload).HasColumnType("jsonb");
        entry.HasIndex(row => new { row.TenantId, row.OwnerId, row.Code }).IsUnique();
        entry.HasIndex(row => new { row.TenantId, row.UnitId, row.Shared });
        var audit = modelBuilder.Entity<ReportEvent>();
        audit.Property(x => x.Snapshot).HasColumnType("jsonb");
        audit.ToTable("ReportEvents");
        audit.HasIndex(x => new { x.TenantId, x.RecordId, x.At });
        base.OnModelCreating(modelBuilder);
    }
}

internal sealed class Entry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string TenantId { get; init; }
    public required Guid OwnerId { get; init; }
    public required Guid UnitId { get; init; }
    public bool Shared { get; set; }
    [AuditSensitive]
    public required string Code { get; init; }
    public int Version { get; set; }
    [AuditSensitive]
    public required string Payload { get; set; }
}

internal sealed class ReportEvent
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required string TenantId { get; init; }
    public required Guid RecordId { get; init; }
    public required Guid ActorId { get; init; }
    public required string Action { get; init; }
    [AuditSensitive]
    public string? Snapshot { get; init; }
    public required int Version { get; init; }
    public required DateTimeOffset At { get; init; }
    public required bool Shared { get; init; }
}
