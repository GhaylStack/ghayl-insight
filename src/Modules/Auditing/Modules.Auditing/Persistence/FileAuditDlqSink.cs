using GhaylInsight.Modules.Auditing.Contracts;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GhaylInsight.Modules.Auditing.Persistence;

/// <summary>
/// Writes dead-lettered audit envelopes as JSONL to a daily-rotated file
/// under <c>{ContentRoot}/audit-dlq/audit-dlq-{yyyy-MM-dd}.jsonl</c>.
///
/// File-based deliberately: it has no dependency on Postgres, Redis, or
/// any other infrastructure that might be the reason the primary sink
/// failed in the first place. Only operator-approved *.jsonl.replay files
/// from this deployment are reconciled on startup.
/// </summary>
public sealed class FileAuditDlqSink : IAuditDlqSink, IDisposable
{
    private readonly string _directory;
    private readonly IAuditSerializer _serializer;
    private readonly ILogger<FileAuditDlqSink> _log;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _writeGate = new(1, 1);

    public FileAuditDlqSink(
        IHostEnvironment env,
        IAuditSerializer serializer,
        ILogger<FileAuditDlqSink> log,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(env);
        _serializer = serializer;
        _log = log;
        _timeProvider = timeProvider;
        _directory = Path.Combine(env.ContentRootPath, "audit-dlq");
    }

    public void Dispose() => _writeGate.Dispose();

    public async Task WriteAsync(IReadOnlyList<AuditEnvelope> batch, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (batch.Count == 0) return;

        try
        {
            Directory.CreateDirectory(_directory);
            var date = _timeProvider.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var path = Path.Combine(_directory, $"audit-dlq-{date}.jsonl");

            // Build the lines off the gate so contention only covers the I/O.
            var sb = new StringBuilder(capacity: batch.Count * 256);
            foreach (var envelope in batch)
            {
                sb.Append(SerializeRecord(envelope)).Append('\n');
            }
            var bytes = Encoding.UTF8.GetBytes(sb.ToString());

            await _writeGate.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                await using var fs = new FileStream(
                    path,
                    new FileStreamOptions
                    {
                        Mode = FileMode.Append,
                        Access = FileAccess.Write,
                        Share = FileShare.Read,
                        Options = FileOptions.Asynchronous | FileOptions.WriteThrough,
                    });
                await fs.WriteAsync(bytes, ct).ConfigureAwait(false);
                await fs.FlushAsync(ct).ConfigureAwait(false);
            }
            finally
            {
                _writeGate.Release();
            }

            AuditingTelemetry.DeadLettered.Add(batch.Count);
            _log.LogWarning("Dead-lettered {Count} audit events to {Path}.", batch.Count, path);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            throw new IOException($"Audit fallback failed for {batch.Count} events. Handoff is incomplete.", ex);
        }
    }

    private static readonly JsonSerializerOptions ReplayOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow
    };

    internal async Task ReconcileAsync(IAuditSink sink, CancellationToken ct)
    {
        // Never ingest an active log or a file left by a different database
        // using this content root. Operators explicitly stage trusted files.
        if (!Directory.Exists(_directory)) return;
        try
        {
            foreach (var file in Directory.EnumerateFiles(_directory, "audit-dlq-*.jsonl.replay"))
            {
                ct.ThrowIfCancellationRequested();
                string name = Path.GetFileName(file);
                try
                {
                    await ReplayFileAsync(file, sink, ct).ConfigureAwait(false);
                    File.Move(file, file + ".done");
                    if (_log.IsEnabled(LogLevel.Information))
                    {
                        _log.LogInformation("Reconciled audit file {Name}.", name);
                    }
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    _log.LogError(ex, "Audit replay incomplete for {Name}. File retained.", name);
                }
            }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            _log.LogError(ex, "Cannot enumerate audit replay files.");
        }
    }

    private sealed record StoredEnvelope(Guid Id, DateTime OccurredAtUtc, DateTime ReceivedAtUtc,
        AuditEventType EventType, AuditSeverity Severity, string? TenantId, string? UserId, string? UserName,
        string? TraceId, string? SpanId, string? CorrelationId, string? RequestId, string? Source,
        AuditTag Tags, string Payload);

    private static async Task ReplayFileAsync(string path, IAuditSink sink, CancellationToken ct)
    {
        var batch = new List<AuditEnvelope>(200);
        bool any = false;
        await foreach (var line in File.ReadLinesAsync(path, ct).ConfigureAwait(false))
        {
            any = true;
            var envelope = JsonSerializer.Deserialize<StoredEnvelope>(line, ReplayOptions)
                ?? throw new JsonException("Missing audit envelope.");
            if (envelope.Id == Guid.Empty || envelope.OccurredAtUtc == default ||
                envelope.ReceivedAtUtc == default || string.IsNullOrWhiteSpace(envelope.Payload) ||
                !Enum.IsDefined(envelope.EventType) || !Enum.IsDefined(envelope.Severity) ||
                envelope.OccurredAtUtc.Kind != DateTimeKind.Utc || envelope.ReceivedAtUtc.Kind != DateTimeKind.Utc)
            {
                throw new JsonException("Incomplete audit envelope.");
            }

            // Legacy JSONL stores Payload as an already serialized JSON string.
            batch.Add(new AuditEnvelope(envelope.Id, envelope.OccurredAtUtc, envelope.ReceivedAtUtc,
                envelope.EventType, envelope.Severity, envelope.TenantId, envelope.UserId, envelope.UserName,
                envelope.TraceId, envelope.SpanId, envelope.CorrelationId, envelope.RequestId, envelope.Source,
                envelope.Tags, JsonSerializer.Deserialize<JsonElement>(envelope.Payload))
            {
                TraceId = envelope.TraceId,
                SpanId = envelope.SpanId
            });
            if (batch.Count < 200) continue;
            await sink.WriteAsync(batch, ct).ConfigureAwait(false);
            batch.Clear();
        }
        if (!any) throw new JsonException("Empty replay file.");
        if (batch.Count > 0) await sink.WriteAsync(batch, ct).ConfigureAwait(false);
    }

    private string SerializeRecord(AuditEnvelope envelope)
    {
        var record = new
        {
            envelope.Id,
            envelope.OccurredAtUtc,
            envelope.ReceivedAtUtc,
            EventType = envelope.EventType.ToString(),
            Severity = envelope.Severity.ToString(),
            envelope.TenantId,
            envelope.UserId,
            envelope.UserName,
            envelope.TraceId,
            envelope.SpanId,
            envelope.CorrelationId,
            envelope.RequestId,
            envelope.Source,
            Tags = envelope.Tags.ToString(),
            Payload = _serializer.SerializePayload(envelope.Payload),
        };
        return JsonSerializer.Serialize(record);
    }
}
