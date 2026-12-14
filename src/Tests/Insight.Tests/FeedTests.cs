using GhaylInsight.Modules.Insight.Contracts.v1;
using GhaylInsight.Modules.Insight.Features.v1;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Insight.Tests;

public sealed class FeedTests
{
    private static readonly Guid Owner = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Change Save = new("JUNE", 0, "save", From: new DateOnly(2026, 6, 1),
        Until: new DateOnly(2026, 7, 1), Metric: "posted-omr-v1", Dimension: "region",
        UnitId: Guid.NewGuid(), Feed: true, IntervalHours: 24);
    private const string Sales = "2026-06-01,A,posted,OMR,1000\n2026-06-02,B,posted,OMR,250\n2026-06-01,A,draft,OMR,9000";
    private const string Lookup = "A,Muscat\nB,Muscat";

    [Theory]
    [InlineData("A,Muscat\n A ,Sur\nB,Dhofar")]
    [InlineData("A,Muscat\nA,Muscat\nB,Dhofar")]
    [InlineData("A,Muscat")]
    [InlineData("A,Muscat\nB,")]
    public void RejectsAmbiguousOrIncompleteJoins(string map) =>
        Assert.True(Feed.Review("acme", Sales, map, null, Save, Owner, Now).MappingRejected);

    [Fact]
    public void RollupConservesTotalsAndBindsApprovalToInputs()
    {
        var preview = Feed.Review("acme", Sales, Lookup, null, Save, Owner, Now).Report!;
        var group = Assert.Single(preview.Data.Groups);
        Assert.Equal(1250, group.Baisa);
        Assert.Equal(2, group.Count);
        Assert.Equal(3, preview.Data.SourceRows);
        Assert.Equal(Now.AddDays(1), preview.Data.Feed!.NextAt);
        Assert.NotEqual(preview.Approval, Feed.Review("other", Sales, Lookup, null, Save, Owner, Now).Report!.Approval);
        Assert.NotEqual(preview.Approval, Feed.Review("acme", Sales, Lookup, null, Save with { IntervalHours = 1 }, Owner, Now).Report!.Approval);
        Assert.NotEqual(preview.Approval, Feed.Review("acme", Sales, Lookup, null, Save, Guid.NewGuid(), Now).Report!.Approval);
    }

    [Fact]
    public void RetriesStopAndMappingOrAuthorizationChangesRequireReview()
    {
        var data = Feed.Review("acme", Sales, Lookup, null, Save, Owner, Now).Report!.Data;
        var receipt = data.Feed!;
        var retry = ScheduleWorker.Resolve(data, receipt, default, Now);
        Assert.Equal(Now.AddMinutes(5), retry.Feed!.NextAt);
        Assert.Equal(data.TotalBaisa, retry.TotalBaisa);
        var again = ScheduleWorker.Resolve(retry, retry.Feed, default, Now);
        Assert.Equal(Now.AddMinutes(15), again.Feed!.NextAt);
        Assert.Null(ScheduleWorker.Resolve(again, again.Feed, default, Now).Feed!.NextAt);
        Assert.Null(ScheduleWorker.Failed(data, receipt, Now, "denied").Feed!.NextAt);
        var changed = Feed.Review("acme", Sales, "A,Sur\nB,Sur", null, Save, Owner, Now);
        Assert.Null(ScheduleWorker.Resolve(data, receipt, changed, Now).Feed!.NextAt);
        var good = Feed.Review("acme", Sales.Replace("1000", "2000", StringComparison.Ordinal), Lookup, null, Save, Owner, Now.AddDays(1));
        var refreshed = ScheduleWorker.Resolve(retry, retry.Feed, good, Now.AddDays(1));
        Assert.Equal(2250, refreshed.TotalBaisa);
        Assert.Equal(0, refreshed.Feed!.Attempts);
        Assert.Equal(Now, refreshed.Feed.ReviewedAt);
        Assert.True(refreshed.Feed.Automatic);
    }

    [Theory]
    [InlineData("A,Muscat\nA,Sur\nB,Muscat", Sales)]
    [InlineData("A,Muscat", Sales)]
    [InlineData("A,Muscat\nB,", Sales)]
    [InlineData(Lookup, Sales + "\n2026-06-03,C,posted,OMR,500")]
    public void InvalidMappingPausesImmediatelyWithoutReplacingTheApprovedSnapshot(string map, string input)
    {
        var approved = Feed.Review("acme", Sales, Lookup, null, Save, Owner, Now).Report!.Data;
        var rejected = Feed.Review("acme", input, map, null, Save, Owner, Now);
        var receipt = approved.Feed!;
        var result = ScheduleWorker.Resolve(approved, receipt, rejected, Now);
        Assert.Null(result.Feed!.NextAt);
        Assert.Equal(0, result.Feed.IntervalHours);
        Assert.Equal(1, result.Feed.Attempts);
        Assert.Equal("mapping", result.Feed.Fault);
        Assert.Equal(receipt.MappingHash, result.Feed.MappingHash);
        Assert.Equal(approved.DatasetVersion, result.DatasetVersion);
        Assert.Equal(approved.TotalBaisa, result.TotalBaisa);
    }

    [Fact]
    public async Task OnlyReadsScopedFilesAndRejectsOverrides()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection().Build();
            config["Insight:FeedDirectory"] = dir.FullName;
            var feed = new Feed(config);
            var unit = Save.UnitId!.Value;
            var stem = Path.Combine(dir.FullName, Feed.FileStem("acme", unit));
            await File.WriteAllTextAsync(stem + ".sales.csv", Sales, TestContext.Current.CancellationToken);
            await File.WriteAllTextAsync(stem + ".regions.csv", Lookup, TestContext.Current.CancellationToken);
            async Task<ReviewedFeed?> Run(string tenant, Change change) =>
                (await feed.LoadAsync(tenant, change.UnitId!.Value, null, change, Owner, Now, TestContext.Current.CancellationToken)).Report;
            Assert.NotNull(await Run("acme", Save));
            Assert.Null(await Run("other", Save));
            Assert.Null(await Run("acme", Save with { UnitId = Guid.NewGuid() }));
            Assert.Null(await Run("acme", Save with { Text = Sales }));
            Assert.Null(await Run("acme", Save with { Shared = true }));
            Assert.Null(await Run("acme", Save with { IntervalHours = -1 }));
            Assert.Equal(Sales, await File.ReadAllTextAsync(stem + ".sales.csv", TestContext.Current.CancellationToken));
        }
        finally
        {
            dir.Delete(true);
        }
    }
}
