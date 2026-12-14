using System.Text.Json.Serialization;

namespace GhaylInsight.Modules.Insight.Contracts.v1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Change(string Code, int Version, string Action, string? Text = null,
    DateOnly? From = null, DateOnly? Until = null, string? Metric = null, string? Dimension = null,
    Guid? UnitId = null, bool Shared = false, DateTimeOffset? SourceAt = null,
    string? Region = null, string? Note = null, bool Feed = false, string? Approval = null, int IntervalHours = 0);

public sealed record FeedReceipt(string SourceHash, string MappingHash, DateTimeOffset ReviewedAt,
    int IntervalHours, DateTimeOffset? NextAt, int Attempts = 0, string? Fault = null, bool Automatic = false);

public sealed record Daily(DateOnly Day, string Name, long Baisa, int Count);

public sealed record Region(string Name, long Baisa, int Count);

public sealed record Document(string Metric, string Dimension, DateOnly From, DateOnly Until, Guid Author,
    DateTimeOffset ImportedAt, int SourceRows, IReadOnlyList<Region> Groups, long TotalBaisa,
    DateTimeOffset? SourceAt, string DatasetVersion, IReadOnlyList<Daily> Days, string? Region, string? Note, FeedReceipt? Feed = null);
