using System.Security.Cryptography;
using System.Text;
using GhaylInsight.Modules.Insight.Contracts.v1;
using Microsoft.Extensions.Configuration;

namespace GhaylInsight.Modules.Insight.Features.v1;

internal sealed record ReviewedFeed(Document Data, IReadOnlyDictionary<string, string> Mapping, string Approval);

internal sealed class Feed(IConfiguration configuration)
{
    private static string Hash(string input) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input)));

    internal static string FileStem(string tenant, Guid unit) => $"{Hash(tenant)}-{unit:N}";

    internal bool Enabled => Path.IsPathFullyQualified(configuration["Insight:FeedDirectory"] ?? string.Empty);

    private static async Task<string> ReadAsync(string path, CancellationToken ct)
    {
        var file = new FileInfo(path);
        if (!file.Exists || file.Length is 0 or > 256000 || file.Attributes.HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException();
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
        var bytes = new byte[checked((int)file.Length)];
        await stream.ReadExactlyAsync(bytes, ct).ConfigureAwait(false);
        if (stream.Length != bytes.Length) throw new InvalidDataException();
        return new UTF8Encoding(false, true).GetString(bytes).TrimStart('\uFEFF').Trim().ReplaceLineEndings("\n");
    }

    internal async Task<ReviewedFeed?> LoadAsync(string tenant, Guid unit, Document? previous, Change change,
        Guid owner, DateTimeOffset now, CancellationToken ct)
    {
        if (!Enabled || change.UnitId != unit || change.Shared || change.Text is not null || change.SourceAt is not null ||
            change.IntervalHours is not (0 or 1 or 24 or 168)) return null;
        string stem = Path.Combine(configuration["Insight:FeedDirectory"]!, FileStem(tenant, unit));
        try
        {
            string sales = await ReadAsync(stem + ".sales.csv", ct).ConfigureAwait(false);
            string lookup = await ReadAsync(stem + ".regions.csv", ct).ConfigureAwait(false);
            return Review(tenant, sales, lookup, previous, change, owner, now);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or DecoderFallbackException)
        {
            return null;
        }
    }

    internal static ReviewedFeed? Review(string tenant, string sales, string lookup, Document? previous,
        Change change, Guid owner, DateTimeOffset now)
    {
        if (lookup.Length > 16100) return null;
        var map = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var row in lookup.Split('\n'))
        {
            var pair = row.Split(',', StringSplitOptions.TrimEntries);
            if (pair.Length != 2 || pair.Any(p => p.Length is 0 or > 160 || p.Any(char.IsControl)) ||
                !map.TryAdd(pair[0], pair[1]) || map.Count > 50) return null;
        }

        // Validate the unjoined extract first. Every source key (including drafts) must resolve once.
        var original = Rules.Apply(previous, change with { Text = sales }, owner, now);
        if (original is null) return null;
        var joined = new StringBuilder();
        foreach (var line in sales.Split('\n'))
        {
            var fields = line.Split(',', StringSplitOptions.TrimEntries);
            if (!map.TryGetValue(fields[1], out var label)) return null;
            fields[1] = label;
            joined.AppendJoin(',', fields).Append('\n');
        }
        var result = Rules.Apply(previous, change with { Text = joined.ToString().TrimEnd() }, owner, now);
        if (result is null || original.SourceRows != result.SourceRows ||
            original.Days.Sum(d => d.Count) != result.Days.Sum(d => d.Count) ||
            original.Days.Sum(d => d.Baisa) != result.Days.Sum(d => d.Baisa)) return null;
        string mapping = Hash(lookup);
        var receipt = new FeedReceipt(original.DatasetVersion, mapping, now, change.IntervalHours,
            change.IntervalHours == 0 ? null : now.AddHours(change.IntervalHours));
        string approval = Hash(System.Text.Json.JsonSerializer.Serialize(new
        {
            tenant, owner, change.Code, change.UnitId, change.Version, change.IntervalHours,
            change.From, change.Until, change.Region, change.Metric, change.Note, original.DatasetVersion, mapping
        }));
        return new ReviewedFeed(result with { Feed = receipt }, map, approval);
    }
}
