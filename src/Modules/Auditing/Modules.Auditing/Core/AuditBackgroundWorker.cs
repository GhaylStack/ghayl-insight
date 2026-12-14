using GhaylInsight.Modules.Auditing.Contracts;
using GhaylInsight.Modules.Auditing.Persistence;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Threading.Channels;

namespace GhaylInsight.Modules.Auditing;

/// <summary>
/// Drains the channel and writes to the configured sink in batches.
/// </summary>
public sealed class AuditBackgroundWorker : BackgroundService
{
    private readonly ChannelAuditPublisher _publisher;
    private readonly IAuditSink _sink;
    private readonly IAuditDlqSink _dlq;
    private readonly ILogger<AuditBackgroundWorker> _logger;

    private readonly int _batchSize;
    private readonly TimeSpan _flushInterval;

    /// <summary>Maximum primary-sink retry attempts per batch before DLQ.</summary>
    private const int MaxRetries = 3;

    /// <summary>Initial retry backoff. Doubled per attempt up to 2s ceiling.</summary>
    private static readonly TimeSpan InitialBackoff = TimeSpan.FromMilliseconds(150);
    private static readonly TimeSpan MaxBackoff = TimeSpan.FromSeconds(2);

    public AuditBackgroundWorker(
        ChannelAuditPublisher publisher,
        IAuditSink sink,
        IAuditDlqSink dlq,
        ILogger<AuditBackgroundWorker> logger,
        int batchSize = 200,
        int flushIntervalMs = 1000)
    {
        _publisher = publisher;
        _sink = sink;
        _dlq = dlq;
        _logger = logger;
        _batchSize = Math.Max(1, batchSize);
        _flushInterval = TimeSpan.FromMilliseconds(Math.Max(50, flushIntervalMs));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<AuditEnvelope>(_batchSize);
        var delayTask = Task.Delay(_flushInterval, stoppingToken);

        try
        {
            if (_dlq is FileAuditDlqSink files)
            {
                await files.ReconcileAsync(_sink, stoppingToken).ConfigureAwait(false);
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                var (shouldContinue, newDelayTask) = await ProcessBatchCycleAsync(batch, delayTask, stoppingToken);
                delayTask = newDelayTask;

                if (!shouldContinue)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Expected during graceful shutdown
        }
        catch (Exception ex)
        {
            // A failed DLQ handoff must fault the worker instead of silently ending consumption.
            await FinalFlushAsync(batch).ConfigureAwait(false);
            throw new InvalidOperationException("Audit pipeline stopped unexpectedly.", ex);
        }

        await FinalFlushAsync(batch);
    }

    private async Task<(bool shouldContinue, Task delayTask)> ProcessBatchCycleAsync(
        List<AuditEnvelope> batch,
        Task delayTask,
        CancellationToken stoppingToken)
    {
        // Security lane drained first so back-pressured publishers unblock fast, then the
        // default lane fills the rest so one flush amortizes both lanes' I/O.
        DrainAvailableItems(_publisher.SecurityReader, batch);
        DrainAvailableItems(_publisher.Reader, batch);

        if (batch.Count >= _batchSize)
        {
            await FlushAsync(batch, stoppingToken);
            return (true, Task.Delay(_flushInterval, stoppingToken));
        }

        // Wait until either lane has data or the flush interval elapses. Channels are never
        // closed (only stoppingToken signals), so any non-delay completion means data is ready.
        var securityWait = _publisher.SecurityReader.WaitToReadAsync(stoppingToken).AsTask();
        var defaultWait = _publisher.Reader.WaitToReadAsync(stoppingToken).AsTask();
        var winner = await Task.WhenAny(securityWait, defaultWait, delayTask);

        if (winner == securityWait || winner == defaultWait)
        {
            return (true, delayTask);
        }

        if (batch.Count > 0)
        {
            await FlushAsync(batch, stoppingToken);
        }

        return (true, Task.Delay(_flushInterval, stoppingToken));
    }

    private void DrainAvailableItems(ChannelReader<AuditEnvelope> reader, List<AuditEnvelope> batch)
    {
        while (batch.Count < _batchSize && reader.TryRead(out var item))
        {
            batch.Add(item);
        }
    }

    // One-shot hosts disable background polling until database creation has finished.
    public Task DrainPendingAsync() => FinalFlushAsync(new List<AuditEnvelope>(_batchSize));

    private async Task FinalFlushAsync(List<AuditEnvelope> batch)
    {
        // BackgroundService has cancelled its execution token. Use an independent deadline
        // and drain both queues, including any in-flight batch interrupted during retry.
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        while (true)
        {
            DrainAvailableItems(_publisher.SecurityReader, batch);
            DrainAvailableItems(_publisher.Reader, batch);
            if (batch.Count == 0) return;

            if (!deadline.IsCancellationRequested)
            {
                await FlushAsync(batch, deadline.Token).ConfigureAwait(false);
            }
            if (batch.Count != 0)
            {
                await _dlq.WriteAsync(batch, CancellationToken.None).ConfigureAwait(false);
                batch.Clear();
            }
        }
    }

    /// <summary>
    /// Attempts to flush <paramref name="batch"/> via the primary sink with
    /// bounded exponential backoff. On exhaustion, hands the batch to the
    /// dead-letter sink so events survive a Postgres outage. Only removes events after a successful write or DLQ handoff.
    /// </summary>
    private async Task FlushAsync(List<AuditEnvelope> batch, CancellationToken ct)
    {
        if (batch.Count == 0) return;

        var sw = Stopwatch.StartNew();
        var snapshot = batch.ToArray();
        try
        {
            for (int attempt = 1; attempt <= MaxRetries; attempt++)
            {
                try
                {
                    await _sink.WriteAsync(snapshot, ct).ConfigureAwait(false);
                    batch.Clear();
                    AuditingTelemetry.Flushed.Add(snapshot.Length);
                    return;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    // Leave batch intact for the independent shutdown drain.
                    return;
                }
                catch (Exception ex)
                {
                    AuditingTelemetry.FlushFailed.Add(1,
                        new KeyValuePair<string, object?>("attempt", attempt));

                    if (attempt == MaxRetries)
                    {
                        _logger.LogError(ex, "Audit sink failed after {Attempts} attempts; sending {Count} events to DLQ.",
                            attempt, snapshot.Length);
                        await _dlq.WriteAsync(snapshot, CancellationToken.None).ConfigureAwait(false);
                        batch.Clear();
                        return;
                    }

                    _logger.LogWarning(ex,
                        "Audit sink flush attempt {Attempt}/{Max} failed; retrying.",
                        attempt, MaxRetries);

                    var backoff = ComputeBackoff(attempt);
                    try { await Task.Delay(backoff, ct).ConfigureAwait(false); }
                    catch (OperationCanceledException) { return; }
                }
            }
        }
        finally
        {
            AuditingTelemetry.FlushDurationMs.Record(sw.Elapsed.TotalMilliseconds);
        }
    }

    private static TimeSpan ComputeBackoff(int attempt)
    {
        var ms = Math.Min(
            MaxBackoff.TotalMilliseconds,
            InitialBackoff.TotalMilliseconds * Math.Pow(2, attempt - 1));
        return TimeSpan.FromMilliseconds(ms);
    }
}
