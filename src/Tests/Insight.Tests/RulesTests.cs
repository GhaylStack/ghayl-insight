using GhaylInsight.Modules.Insight.Contracts.v1;
using GhaylInsight.Modules.Insight.Features.v1;
using Xunit;

namespace Insight.Tests;

public sealed class RulesTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 6, 9, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 6, 10);

    [Fact]
    public void ScopeAndDate()
    {
        Assert.True(Records.Allowed("acme", "acme", Actor));
        Assert.False(Records.Allowed("acme", "globex", Actor));
        Assert.False(Records.Allowed("root", "root", Actor));
        Assert.False(Records.Allowed(null, null, Actor));
        Assert.False(Records.Allowed("acme", "acme", Guid.Empty));
        Assert.Equal(Today, Rules.Today(Now));
        Assert.Equal(Today.AddDays(-1), Rules.Today(Now.AddMinutes(-1)));
        Assert.Equal("LT-007", Rules.Normalize(" lt-007 "));
        Assert.Null(Rules.Normalize("a/b"));
    }

    [Fact]
    public void SumsBaisaWithoutFloatingPointAndExcludesDraftsAndUpperBoundary()
    {
        var change = new Change("JUNE", 0, "save",
            "2026-06-01,Muscat,posted,OMR,1000\n2026-06-03,Muscat,posted,OMR,250\n" +
            "2026-06-02,Dhofar,posted,OMR,500\n2026-06-04,Muscat,draft,OMR,9000\n2026-07-01,Muscat,posted,OMR,400",
            new DateOnly(2026, 6, 1), new DateOnly(2026, 7, 1), "posted-omr-v1", "region");
        var result = Rules.Apply(null, change, Actor, Now)!;
        Assert.Equal(1750L, result.TotalBaisa);
        Assert.Equal(1250L, result.Groups[0].Baisa);
        Assert.Equal(2, result.Groups[0].Count);
        Assert.Null(Rules.Apply(result, change, Actor, Now));
        Assert.Null(Rules.Apply(null, change with { Metric = "custom" }, Actor, Now));
        Assert.Null(Rules.Apply(null, change with { Until = change.From }, Actor, Now));
        Assert.Null(Rules.Apply(null, change with { Text = "2026-06-01,Muscat,posted,USD,100" }, Actor, Now));
        var zero = change with { Text = "2026-06-01,Muscat,posted,OMR,0" };
        Assert.Single(Rules.Apply(null, zero, Actor, Now)!.Groups);
        Assert.Empty(Rules.Apply(null, zero with { From = Today }, Actor, Now)!.Groups);
    }

    private static Change Import(string input) => new("June", 0, "save", input,
        new DateOnly(2026, 6, 1), new DateOnly(2026, 7, 1), "posted-omr-v1", "region");

    [Theory]
    [InlineData("2026-02-30,A,posted,OMR,1")]
    [InlineData("2026-06-01,A,posted,OMR,1\0")]
    [InlineData("2026-06-01,A,posted,OMR,-1")]
    [InlineData("2026-06-01,A,draft,OMR,1.5")]
    [InlineData("2026-06-01,A,posted,OMR,1000000001")]
    [InlineData("2026-06-01,A,pending,OMR,1")]
    [InlineData("2026-06-01,A,posted,USD,1")]
    public void RejectWholeBatch(string invalid) =>
        Assert.Null(Rules.Apply(null, Import("2026-06-01,A,posted,OMR,1\n" + invalid), Actor, Now));

    [Fact]
    public void BatchAndGroupLimitsAreInclusive()
    {
        const string row = "2026-06-01,A,posted,OMR,1000000000";
        var full = string.Join('\n', Enumerable.Repeat(row, 1000));
        Assert.Equal(1_000_000_000_000L, Rules.Apply(null, Import(full.PadRight(64000)), Actor, Now)!.TotalBaisa);
        Assert.Null(Rules.Apply(null, Import(full.PadRight(64001)), Actor, Now));
        Assert.Null(Rules.Apply(null, Import(full + "\n" + row), Actor, Now));
        var fifty = string.Join('\n', Enumerable.Range(1, 50).Select(i => $"2026-06-01,{i},posted,OMR,0"));
        Assert.Equal(50, Rules.Apply(null, Import(fifty), Actor, Now)!.Groups.Count);
        Assert.Null(Rules.Apply(null, Import(fifty + "\n" + row), Actor, Now));
    }

    [Fact]
    public void TrimmedRegionFiltersMatchOrdinallyInReportAndCsv()
    {
        var change = Import("2026-06-01,Muscat,posted,OMR,1000\n2026-06-02,muscat,posted,OMR,250");
        var data = Rules.Apply(null, change, Actor, Now)!;
        var selected = Rules.Filter(data, data.From, data.Until, " Muscat ");
        Assert.Equal("Muscat", selected.Region);
        Assert.Equal(1000, selected.TotalBaisa);
        var csv = Rules.Csv(selected);
        Assert.Contains("Muscat", csv, StringComparison.Ordinal);
        Assert.DoesNotContain("muscat", csv, StringComparison.Ordinal);
        Assert.Equal(1250, Rules.Filter(data, data.From, data.Until, "  ").TotalBaisa);
    }

    [Fact]
    public void RefilterAndExportExactPostedAmounts()
    {
        var change = Import("2026-06-01,مسقط,posted,OMR,1000\n2026-06-02,مسقط,posted,OMR,250\n2026-06-01,=x\"y,posted,OMR,500");
        var data = Rules.Apply(null, change with { Metric = "posted-count-v1" }, Actor, Now)!;
        Assert.Equal(1750, data.TotalBaisa);
        Assert.Equal(3, data.Groups.Sum(g => g.Count));
        var selected = Rules.Filter(data, data.From, data.Until, "مسقط");
        Assert.Equal(1250, selected.TotalBaisa);
        Assert.Contains("مسقط\",2,1250,1.250", Rules.Csv(selected), StringComparison.Ordinal);
        Assert.Contains("\"'=x\"\"y\"", Rules.Csv(data), StringComparison.Ordinal);
        Assert.Null(Rules.Apply(null, change with { Dimension = "sql" }, Actor, Now));
        Assert.Null(Rules.Apply(data, change with { Action = "refresh" }, Guid.NewGuid(), Now));
    }
}
