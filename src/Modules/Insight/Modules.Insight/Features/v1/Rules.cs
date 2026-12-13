using GhaylInsight.Modules.Insight.Contracts.v1;

namespace GhaylInsight.Modules.Insight.Features.v1;

internal static class Rules
{
    private static readonly TimeZoneInfo Muscat = TimeZoneInfo.FindSystemTimeZoneById("Asia/Muscat");

    internal static DateOnly Today(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Muscat).DateTime);

    internal static string? Normalize(string? code)
    {
        var value = code?.Trim().ToUpperInvariant();
        return value is { Length: > 0 and <= 64 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
            ? value : null;
    }

    private static bool Valid(string? text) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= 160 && !text.Any(char.IsControl);

    internal static Document? Apply(Document? current, Change change, Guid actor, DateTimeOffset now)
    {
        if (current is not null || change.Action != "save" || change.Metric != "posted-omr-v1" ||
            change.Dimension != "region" || change.From is not DateOnly start ||
            change.Until is not DateOnly end || end <= start ||
            change.Text is not { Length: > 0 and <= 64000 } input) return null;

        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var rows = input.Trim().Split('\n');
        if (rows.Length > 1000) return null;
        var buckets = new Dictionary<string, Region>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var fields = row.Split(',', StringSplitOptions.TrimEntries);
            if (fields.Length != 5 || !DateOnly.TryParseExact(fields[0], "yyyy-MM-dd", culture,
                System.Globalization.DateTimeStyles.None, out var day) ||
                !Valid(fields[1]) || fields[2] is not ("posted" or "draft") || fields[3] != "OMR" ||
                !long.TryParse(fields[4], System.Globalization.NumberStyles.None, culture, out var amount) ||
                amount > 1_000_000_000) return null;
            if (fields[2] != "posted" || day < start || day >= end) continue;
            string region = fields[1];
            var prior = buckets.GetValueOrDefault(region) ?? new Region(region, 0, 0);
            buckets[region] = prior with { Baisa = prior.Baisa + amount, Count = prior.Count + 1 };
            if (buckets.Count > 50) return null;
        }
        return new Document(change.Metric, change.Dimension, start, end, actor, now, rows.Length,
            buckets.Values.OrderByDescending(group => group.Baisa).ThenBy(group => group.Name, StringComparer.Ordinal).ToArray(),
            buckets.Values.Sum(group => group.Baisa));
    }
}
