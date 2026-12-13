using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylInsight.Framework.Shared.Multitenancy;
using GhaylInsight.Modules.Auditing;
using GhaylInsight.Modules.Auditing.Contracts;
using GhaylInsight.Modules.Auditing.Persistence;
using GhaylInsight.Modules.Multitenancy.Services;
using Integration.Tests.Infrastructure;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using System.Text.Json;

namespace Integration.Tests.Tests.Insight;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class AuditLifecycleTests(GhaylWebApplicationFactory factory)
{
    [Fact]
    public async Task RootCatalogInsertPersistsOnceDespiteConcurrentStartup()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(TestConstants.RootTenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var db = services.GetRequiredService<AuditDbContext>();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var candidates = db.AuditRecords.AsNoTracking().Where(a => a.Source == "TenantDbContext"
            && a.EventType == (int)AuditEventType.EntityChange);
        while (!await candidates.AnyAsync(deadline.Token)) await Task.Delay(75, deadline.Token);
        var entries = await candidates.Select(a => a.PayloadJson).ToListAsync(deadline.Token);
        var inserts = entries.Count(json =>
        {
            using var payload = JsonDocument.Parse(json);
            var root = payload.RootElement;
            return root.TryGetProperty("table", out var table) && table.GetString() == "Tenants" &&
                root.GetProperty("operation").GetString() == "Insert" &&
                root.GetProperty("key").GetString() == "Id:root";
        });
        inserts.ShouldBe(1);
    }

    [Fact]
    public async Task SharedThemeFillCompletesAfterRequestScopeDisposal()
    {
        var delayed = new DeferredCache();
        Task[] pending;
        await using (var request = factory.Services.CreateAsyncScope())
        {
            var theme = ActivatorUtilities.CreateInstance<TenantThemeService>(request.ServiceProvider, delayed);
            pending = [theme.GetThemeAsync(TestConstants.RootTenantId), theme.GetDefaultThemeAsync()];
        }

        // Release both factories only after the request context has been disposed.
        pending.ShouldAllBe(task => !task.IsCompleted);
        delayed.Resume.SetResult();
        await Task.WhenAll(pending);
        pending.ShouldAllBe(task => task.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task ShutdownDuringWriteDrainsBothLanesEvenAfterAmbiguousCommit()
    {
        var queue = ActivatorUtilities.CreateInstance<ChannelAuditPublisher>(factory.Services);
        var interrupted = new InterruptAfterCommit(factory.Services.GetRequiredService<IAuditSink>());
        using var worker = new AuditBackgroundWorker(queue, interrupted, new UnexpectedFallback(),
            NullLogger<AuditBackgroundWorker>.Instance, batchSize: 2);
        var events = Enumerable.Range(0, 9).Select(i =>
            Envelope(i % 2 == 0 ? AuditEventType.Security : AuditEventType.EntityChange)).ToArray();
        foreach (var item in events) await queue.PublishAsync(item);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await worker.StartAsync(timeout.Token);
        await interrupted.Committed.Task.WaitAsync(timeout.Token);
        await worker.StopAsync(timeout.Token);
        interrupted.Attempts.ShouldBe(6);
        await AssertStoredAsync(events);
    }

    [Fact]
    public async Task ExhaustedRetriesSurviveRestartAndReconcileWithoutDuplicates()
    {
        var folder = Directory.CreateTempSubdirectory("insight-audit-");
        try
        {
            var environment = new ReplayHost(folder.FullName);
            var queue = ActivatorUtilities.CreateInstance<ChannelAuditPublisher>(factory.Services);
            using var files = ActivatorUtilities.CreateInstance<FileAuditDlqSink>(factory.Services, environment);
            var failure = new Outage();
            using var writer = new AuditBackgroundWorker(queue, failure, files, NullLogger<AuditBackgroundWorker>.Instance);
            var first = Envelope(AuditEventType.EntityChange);
            var second = Envelope(AuditEventType.Security);
            await queue.PublishAsync(first);
            await queue.PublishAsync(second);
            await writer.DrainPendingAsync();
            failure.Attempts.ShouldBe(3);
            var path = Directory.GetFiles(Path.Combine(folder.FullName, "audit-dlq"), "*.jsonl").Single();
            (await File.ReadAllLinesAsync(path)).Length.ShouldBe(2);

            var sink = factory.Services.GetRequiredService<IAuditSink>();
            await sink.WriteAsync([first], CancellationToken.None);
            // Simulate explicit operator approval after checking deployment and file provenance.
            var corrupt = Path.Combine(folder.FullName, "audit-dlq", "audit-dlq-invalid.jsonl.replay");
            await File.WriteAllTextAsync(corrupt, "{malformed");
            File.Move(path, path + ".replay");
            using var restartFiles = ActivatorUtilities.CreateInstance<FileAuditDlqSink>(factory.Services, environment);
            using var restart = new AuditBackgroundWorker(
                ActivatorUtilities.CreateInstance<ChannelAuditPublisher>(factory.Services),
                sink, restartFiles, NullLogger<AuditBackgroundWorker>.Instance);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            await restart.StartAsync(timeout.Token);
            while (!File.Exists(path + ".replay.done")) await Task.Delay(50, timeout.Token);
            await restart.StopAsync(timeout.Token);
            await AssertStoredAsync([first, second]);
            File.Exists(corrupt).ShouldBeTrue();
            File.Exists(corrupt + ".done").ShouldBeFalse();
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task FailedFallbackCannotAcknowledgeTheBatch()
    {
        var folder = Directory.CreateTempSubdirectory("insight-blocked-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "audit-dlq"), "synthetic obstruction");
            using var files = ActivatorUtilities.CreateInstance<FileAuditDlqSink>(factory.Services, new ReplayHost(folder.FullName));
            await Should.ThrowAsync<IOException>(() => files.WriteAsync([Envelope(AuditEventType.EntityChange)], CancellationToken.None));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task DuplicateIdRequiresIdenticalMetadataAndPayload()
    {
        var sink = factory.Services.GetRequiredService<IAuditSink>();
        var first = Envelope(AuditEventType.Security);
        var conflicting = new AuditEnvelope(first.Id, first.OccurredAtUtc, first.ReceivedAtUtc, first.EventType,
            first.Severity, first.TenantId, first.UserId, first.UserName, first.TraceId, first.SpanId,
            first.CorrelationId, first.RequestId, first.Source, first.Tags, new { marker = "different" });
        await sink.WriteAsync([first, first], CancellationToken.None);
        await Should.ThrowAsync<InvalidDataException>(() => sink.WriteAsync([conflicting], CancellationToken.None));
        await AssertStoredAsync([first]);
    }

    [Fact]
    public async Task MissingTenantIsNeverAcknowledgedOrRoutedToRoot()
    {
        var sink = factory.Services.GetRequiredService<IAuditSink>();
        var missing = Envelope(AuditEventType.EntityChange, "absent-" + Guid.NewGuid().ToString("N"));
        var existing = Envelope(AuditEventType.Security);
        await Should.ThrowAsync<InvalidOperationException>(() => sink.WriteAsync([existing, missing], CancellationToken.None));
        await sink.WriteAsync([existing], CancellationToken.None);
        await AssertStoredAsync([existing], missing.Id);
    }

    private static AuditEnvelope Envelope(AuditEventType type, string? tenant = null) =>
        new(Guid.NewGuid(), DateTime.UtcNow, DateTime.UtcNow, type, AuditSeverity.Information, tenant,
            null, null, null, null, null, null, "SyntheticTenantLifecycle", AuditTag.None, new { marker = "synthetic" });

    private async Task AssertStoredAsync(AuditEnvelope[] expected, Guid? excluded = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var tenant = await services.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(TestConstants.RootTenantId);
        services.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var ids = expected.Select(x => x.Id).Append(excluded ?? Guid.Empty).ToArray();
        var rows = await services.GetRequiredService<AuditDbContext>().AuditRecords.AsNoTracking()
            .Where(r => ids.Contains(r.Id)).ToListAsync();
        rows.Count.ShouldBe(expected.Length);
        foreach (var audit in expected)
        {
            var row = rows.Single(r => r.Id == audit.Id);
            row.TenantId.ShouldBe(TestConstants.RootTenantId);
            row.EventType.ShouldBe((int)audit.EventType);
            row.TraceId.ShouldBe(audit.TraceId);
            row.SpanId.ShouldBe(audit.SpanId);
            row.Source.ShouldBe(audit.Source);
            row.ReceivedAtUtc.Ticks.ShouldBe(audit.ReceivedAtUtc.Ticks / 10 * 10);
            using var payload = JsonDocument.Parse(row.PayloadJson);
            payload.RootElement.GetProperty("marker").GetString().ShouldBe("synthetic");
        }
    }

    private sealed class InterruptAfterCommit(IAuditSink sink) : IAuditSink
    {
        public TaskCompletionSource Committed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public int Attempts { get; private set; }
        public async Task WriteAsync(IReadOnlyList<AuditEnvelope> batch, CancellationToken ct)
        {
            Attempts++;
            await sink.WriteAsync(batch, ct);
            if (Attempts != 1) return;
            Committed.SetResult();
            await Task.Delay(Timeout.Infinite, ct);
        }
    }

    private sealed class UnexpectedFallback : IAuditDlqSink
    {
        public Task WriteAsync(IReadOnlyList<AuditEnvelope> batch, CancellationToken ct) =>
            throw new InvalidOperationException("Unexpected fallback");
    }

    private sealed class Outage : IAuditSink
    {
        public int Attempts { get; private set; }
        public Task WriteAsync(IReadOnlyList<AuditEnvelope> batch, CancellationToken ct)
        {
            Attempts++;
            throw new IOException("Synthetic outage");
        }
    }

    private sealed class ReplayHost(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Testing";
        public string ApplicationName { get; set; } = "Insight";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class DeferredCache : HybridCache
    {
        public TaskCompletionSource Resume { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<T> GetOrCreateAsync<TState, T>(string key, TState state,
            Func<TState, CancellationToken, ValueTask<T>> factory, HybridCacheEntryOptions? options = null,
            IEnumerable<string>? tags = null, CancellationToken cancellationToken = default)
        {
            await Resume.Task.WaitAsync(cancellationToken);
            return await factory(state, cancellationToken);
        }

        public override ValueTask SetAsync<T>(string key, T value, HybridCacheEntryOptions? options = null,
            IEnumerable<string>? tags = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public override ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
