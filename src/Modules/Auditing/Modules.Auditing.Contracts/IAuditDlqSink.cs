namespace GhaylInsight.Modules.Auditing.Contracts;

/// <summary>
/// Fallback destination for audit batches that the primary sink could not
/// persist. Implementations must be reliable and self-contained — the DLQ
/// is the last line of defence, so it cannot share infrastructure with the
/// primary sink (e.g. don't send the SQL DLQ to the same Postgres that
/// just failed). Recommended targets: local JSONL file with daily rotation,
/// or a queue with at-least-once delivery.
/// </summary>
public interface IAuditDlqSink
{
    /// <summary>
    /// Persist a batch that exhausted all primary-sink retries. Throw on failure so
    /// the caller cannot acknowledge an incomplete handoff.
    /// </summary>
    Task WriteAsync(IReadOnlyList<AuditEnvelope> batch, CancellationToken ct);
}
