using System.Text.Json.Serialization;

namespace GhaylInsight.Modules.Insight.Contracts.v1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Change(string Code, int Version, string Action, string? Text = null,
    DateOnly? From = null, DateOnly? Until = null, string? Metric = null, string? Dimension = null);

public sealed record Region(string Name, long Baisa, int Count);

public sealed record Document(string Metric, string Dimension, DateOnly From, DateOnly Until, Guid Author,
    DateTimeOffset ImportedAt, int SourceRows, IReadOnlyList<Region> Groups, long TotalBaisa);
