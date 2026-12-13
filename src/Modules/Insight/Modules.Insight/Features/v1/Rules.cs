using System.Security.Cryptography;
using System.Text;
using GhaylInsight.Modules.Insight.Contracts.v1;

namespace GhaylInsight.Modules.Insight.Features.v1;

internal static class Rules
{
    internal sealed record MetricDefinition(string Id, int Version, string Unit, string Dimension,
        string Aggregate, string English, string Arabic);

    internal static readonly IReadOnlyList<MetricDefinition> Metrics =
    [
        new("posted-omr-v1", 1, "OMR baisa", "region", "sum", "Posted revenue", "الإيراد المرحّل"),
        new("posted-count-v1", 1, "rows", "region", "count", "Posted rows", "القيود المرحّلة")
    ];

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

    internal static Document? Apply(Document? current, Change change, Guid actor, DateTimeOffset now) =>
        Apply(current, change, actor, now, out _);

    internal static Document? Apply(Document? current, Change change, Guid actor, DateTimeOffset now, out string failure)
    {
        failure = "definition";
        if ((current is null ? change.Action != "save" : change.Action != "refresh" || current.Author != actor) ||
            change.Shared && change.UnitId is null || change.SourceAt > now || !Metrics.Any(m => m.Id == change.Metric && m.Dimension == change.Dimension) ||
            change.Note is not null && !Valid(change.Note) || change.Region is not null && !Valid(change.Region) ||
            change.From is not DateOnly start ||
            change.Until is not DateOnly end || end <= start ||
            change.Metric is null || change.Dimension is null) return null;

        failure = "size";
        if (change.Text is not { Length: > 0 and <= 64000 } input) return null;

        var culture = System.Globalization.CultureInfo.InvariantCulture;
        var rows = input.Trim().Split('\n');
        if (rows.Length > 1000) return null;
        failure = "row";
        var days = new Dictionary<(DateOnly, string), Daily>();
        var regions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            var fields = row.Split(',', StringSplitOptions.TrimEntries);
            if (fields.Length != 5 || !DateOnly.TryParseExact(fields[0], "yyyy-MM-dd", culture,
                System.Globalization.DateTimeStyles.None, out var day) ||
                !Valid(fields[1]) || fields[2] is not ("posted" or "draft") || fields[3] != "OMR" ||
                !fields[4].All(char.IsAsciiDigit) || !long.TryParse(fields[4], System.Globalization.NumberStyles.None, culture, out var amount) ||
                amount > 1_000_000_000) return null;
            string region = fields[1];
            regions.Add(region);
            if (regions.Count > 50)
            {
                failure = "regions";
                return null;
            }
            if (fields[2] != "posted") continue;
            var key = (day, region);
            var prior = days.GetValueOrDefault(key) ?? new Daily(day, region, 0, 0);
            days[key] = prior with { Baisa = prior.Baisa + amount, Count = prior.Count + 1 };
        }
        failure = string.Empty;
        var report = new Document(change.Metric, change.Dimension, start, end, actor, now, rows.Length,
            [], 0, change.SourceAt?.ToUniversalTime(),
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input.Trim().ReplaceLineEndings("\n")))),
            days.Values.ToArray(), change.Region?.Trim(), change.Note?.Trim());
        return Filter(report, start, end, report.Region);
    }

    internal static Document Filter(Document report, DateOnly start, DateOnly end, string? region)
    {
        region = region?.Trim();
        var groups = report.Days.Where(d => d.Day >= start && d.Day < end &&
                (string.IsNullOrEmpty(region) || d.Name == region))
            .GroupBy(d => d.Name, StringComparer.Ordinal)
            .Select(g => new Region(g.Key, g.Sum(d => d.Baisa), g.Sum(d => d.Count)))
            .OrderByDescending(g => report.Metric == "posted-count-v1" ? g.Count : g.Baisa)
            .ThenBy(g => g.Name, StringComparer.Ordinal).ToArray();
        return report with { Groups = groups, TotalBaisa = groups.Sum(g => g.Baisa),
            From = start, Until = end, Region = region };
    }

    internal static string Csv(Document report)
    {
        var output = new StringBuilder("\uFEFFRegion,PostedRows,Baisa,OMR,From,UntilExclusive,Metric,DatasetVersion\r\n");
        foreach (var group in report.Groups)
        {
            var name = group.Name.Replace("\"", "\"\"", StringComparison.Ordinal);
            if (!char.IsLetterOrDigit(name[0])) name = "'" + name;
            output.Append(System.Globalization.CultureInfo.InvariantCulture,
                $"\"{name}\",{group.Count},{group.Baisa},{group.Baisa / 1000m:F3},{report.From:yyyy-MM-dd},{report.Until:yyyy-MM-dd},{report.Metric},{report.DatasetVersion}\r\n");
        }
        return output.ToString();
    }
}
