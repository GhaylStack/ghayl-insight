using static Integration.Tests.Infrastructure.OrganizationScenario;
using GhaylInsight.Modules.Insight.Features.v1;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using GhaylInsight.Modules.Auditing.Persistence;
using GhaylInsight.Modules.Insight.Data;
using GhaylInsight.Framework.Shared.Constants;
using GhaylInsight.Modules.Insight.Contracts.Authorization;
using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using GhaylInsight.Framework.Shared.Multitenancy;
using GhaylInsight.Modules.Identity.Domain;
using Integration.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using System.Text.Json;

namespace Integration.Tests.Tests.Insight;

[Collection(GhaylCollectionDefinition.Name)]
public sealed class ProductBoundaryTests(GhaylWebApplicationFactory factory)
{
    private const string Route = "/api/v1/insight/records";
    private readonly AuthHelper _auth = new(factory);

    [Fact]
    public async Task AnonymousCannotReadOrWrite()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("tenant", TestConstants.RootTenantId);
        await AssertDeniedAsync(client, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TenantAndRoleBoundariesPersistAcrossRequests()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        await AssertDeniedAsync(root, HttpStatusCode.Forbidden);
        string suffix = Guid.NewGuid().ToString("N")[..8];
        string tenantId = $"first-{suffix}";
        using var first = await ProvisionAsync(root, tenantId);
        using var second = await ProvisionAsync(root, $"other-{suffix}");
        var (memberClient, _) = await MemberAsync(first, tenantId);
        using var basic = memberClient;

        var unit = await UnitAsync(first, await TypeAsync(first));
        var otherUnit = await UnitAsync(second, await TypeAsync(second));
        using var wrongUnit = await first.PostAsJsonAsync(Route, NewRecord("Foreign", otherUnit));
        wrongUnit.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        var race = await Task.WhenAll(first.PostAsJsonAsync(Route, NewRecord("Muscat", unit)),
            first.PostAsJsonAsync(Route, NewRecord("Muscat", unit)));
        race.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        using var created = race.Single(r => r.IsSuccessStatusCode);
        created.StatusCode.ShouldBe(HttpStatusCode.OK);
        await AssertDeniedAsync(basic, HttpStatusCode.Forbidden);
        using var foreign = JsonDocument.Parse(await second.GetStringAsync(Route));
        foreign.RootElement.GetProperty("items").GetArrayLength().ShouldBe(0);

        using var foreignWrite = await second.PostAsJsonAsync(Route, new { code = "P1", unitId = otherUnit, version = 1, action = "save", text = "Foreign" });
        foreignWrite.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var sameCode = await second.PostAsJsonAsync(Route, NewRecord("Dhofar", otherUnit));
        sameCode.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var reloaded = await _auth.CreateAuthenticatedClientAsync(
            $"{tenantId}-admin@tenant.com", TestConstants.DefaultPassword, tenantId);
        var own = await reloaded.GetStringAsync(Route);
        own.ShouldContain("Muscat");
        own.ShouldNotContain("Dhofar");
        var other = await second.GetStringAsync(Route);
        other.ShouldContain("Dhofar");
        other.ShouldNotContain("Muscat");
        using var snapshot = JsonDocument.Parse(own);
        var report = snapshot.RootElement.GetProperty("items")[0].GetProperty("data");
        report.GetProperty("totalBaisa").GetInt64().ShouldBe(1250L);
        report.GetProperty("groups").GetArrayLength().ShouldBe(1);
        own.ShouldNotContain("Hidden");
        var id = snapshot.RootElement.GetProperty("items")[0].GetProperty("id").GetGuid();
        var download = $"{Route}/{id}/csv?revision=1";
        (await second.GetAsync(download)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await basic.GetAsync(download)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await first.GetStringAsync(download)).ShouldContain("1250,1.250");
        (await first.GetStringAsync(download + "&region=Dhofar")).ShouldNotContain("Muscat");
        using var duplicate = await first.PostAsJsonAsync(Route, NewRecord("Replacement", unit));
        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        using var invalid = await first.PostAsJsonAsync(Route, new
        {
            unitId = unit, code = "P2", version = 0, action = "save", metric = "unapproved", dimension = "region",
            from = "2026-06-01", until = "2026-07-01", text = "2026-06-03,Muscat,posted,OMR,200"
        });
        invalid.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await first.GetStringAsync(Route)).ShouldNotContain("Replacement");
        var change = new { unitId = unit, code = "P1", version = 1, action = "refresh", metric = "posted-omr-v1",
            dimension = "region", from = "2026-06-01", until = "2026-07-01", text = "2026-06-02,New,posted,OMR,500" };
        (await first.PostAsJsonAsync(Route, change with { text = "bad" })).StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        var warning = (await first.GetFromJsonAsync<JsonElement>(Route)).GetProperty("items")[0];
        warning.GetProperty("refreshFailed").GetBoolean().ShouldBeTrue();
        warning.GetProperty("data").GetProperty("totalBaisa").GetInt64().ShouldBe(1250L);
        var failed = warning.GetProperty("history")[0];
        failed.GetProperty("action").GetString().ShouldBe("invalid");
        failed.GetProperty("reason").GetString().ShouldBe("row");
        failed.GetProperty("actorId").GetGuid().ShouldNotBe(Guid.Empty);
        var edits = await Task.WhenAll(first.PostAsJsonAsync(Route, change), first.PostAsJsonAsync(Route, change));
        edits.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
        edits.Count(r => r.StatusCode == HttpStatusCode.Conflict).ShouldBe(1);
        (await first.GetStringAsync($"{Route}/{id}?revision=1")).ShouldContain("Muscat");
        (await first.GetAsync(download)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await first.GetStringAsync($"{Route}/{id}/csv?revision=2")).ShouldContain("500,0.500");
    }

    [Fact]
    public async Task SharingRequiresLiveUnitGrantAndNeverGrantsHistory()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        string tenantId = $"scope-{Guid.NewGuid().ToString("N")[..8]}";
        using var admin = await ProvisionAsync(root, tenantId);
        var type = await TypeAsync(admin);
        var unit = await UnitAsync(admin, type);
        var other = await UnitAsync(admin, type);
        var (client, userId) = await MemberAsync(admin, tenantId, true);
        using var reader = client;
        var grant = await PostIdAsync(admin, $"units/{unit}/grants", new
        {
            id = unit, userId, permission = InsightPermissions.View, includeDescendants = false,
            validFromUtc = DateTimeOffset.UtcNow.AddDays(-1)
        });
        using var created = await admin.PostAsJsonAsync(Route, NewRecord("Muscat", unit));
        created.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var id = document.RootElement.GetProperty("id").GetGuid();
        var link = $"{Route}?reportId={id}";
        (await reader.GetStringAsync(link)).ShouldNotContain("Muscat");
        (await admin.PostAsJsonAsync(Route, new { code = "P1", version = 1, unitId = unit, action = "refresh", text = "bad" }))
            .StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await admin.PostAsJsonAsync(Route, new { code = "P1", version = 1, unitId = unit, action = "share", shared = true }))
            .EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync(Route, new
        {
            code = "P2", unitId = other, shared = true, version = 0, action = "save", metric = "posted-omr-v1",
            dimension = "region", from = "2026-06-01", until = "2026-07-01", text = "2026-06-02,Excluded,posted,OMR,7000"
        })).EnsureSuccessStatusCode();
        (await reader.GetStringAsync(Route)).ShouldNotContain("Excluded");
        using var shared = JsonDocument.Parse(await reader.GetStringAsync(link));
        var item = shared.RootElement.GetProperty("items")[0];
        item.GetProperty("data").GetProperty("totalBaisa").GetInt64().ShouldBe(1250L);
        item.GetProperty("history").GetArrayLength().ShouldBe(0);
        item.GetProperty("refreshFailed").GetBoolean().ShouldBeTrue();
        using var owned = JsonDocument.Parse(await admin.GetStringAsync(link));
        owned.RootElement.GetProperty("items")[0].GetProperty("history").GetArrayLength().ShouldBe(2);
        (await reader.GetAsync($"{Route}/{id}?revision=1")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var download = $"{Route}/{id}/csv?revision=2";
        (await reader.GetStringAsync(download)).ShouldContain("Muscat");
        (await reader.GetStringAsync(download + "&region=%20Muscat%20")).ShouldContain("1250,1.250");
        (await admin.PostAsync($"/api/v1/organizations/units/{unit}/grants/{grant}/revoke", null)).EnsureSuccessStatusCode();
        (await reader.GetStringAsync(link)).ShouldNotContain("Muscat");
        (await reader.GetAsync(download)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ProvisionedTenantValidatesWholeExtractAndAuditsScopedExports()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        var tenantId = $"extract-{Guid.NewGuid().ToString("N")[..8]}";
        using var owner = await ProvisionAsync(root, tenantId);
        var unit = await UnitAsync(owner, await TypeAsync(owner));
        var subject = new JwtSecurityTokenHandler().ReadJwtToken(owner.DefaultRequestHeaders.Authorization!.Parameter).Subject;
        using var start = await root.PostAsJsonAsync($"{TestConstants.IdentityBasePath}/impersonation/start",
            new { targetUserId = subject, targetTenantId = tenantId, reason = "Insight boundary test" });
        start.EnsureSuccessStatusCode();
        using var impersonated = factory.CreateClient();
        impersonated.DefaultRequestHeaders.Add("tenant", tenantId);
        impersonated.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            (await start.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("accessToken").GetString());
        await AssertDeniedAsync(impersonated, HttpStatusCode.Forbidden);

        const string one = "2026-06-01,PrivateMarker,posted,OMR,1000000000";
        var thousand = string.Join('\n', Enumerable.Repeat(one, 1000));
        var fifty = string.Join('\n', Enumerable.Range(1, 50).Select(i => $"2026-06-01,{i},posted,OMR,0"));
        var input = new
        {
            code = "SENSITIVE-CODE", unitId = unit, version = 0, action = "save", from = "2026-06-01",
            until = "2026-07-01", metric = "posted-omr-v1", dimension = "region", text = thousand.PadRight(64000)
        };
        foreach (var bad in new[]
        {
            thousand.PadRight(64001), thousand + "\n" + one, fifty + "\n" + one, "2026-02-30,A,posted,OMR,1",
            "2026-06-02,A,unknown,OMR,10", "2026-06-02,A,posted,OMR,1.25", "2026-06-02,A,posted,OMR,-1",
            "2026-06-02,A,posted,USD,1", "2026-06-02,A,posted,OMR,1000000001"
        })
        {
            using var rejected = await owner.PostAsJsonAsync(Route, input with { text = bad });
            rejected.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        }
        foreach (var invalid in new[]
        {
            input with { from = input.until }, input with { from = "2026-08-01" },
            input with { dimension = "unit" }, input with { metric = "SUM(amount)" }
        })
        {
            using var rejected = await owner.PostAsJsonAsync(Route, invalid);
            rejected.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        }
        using var sql = await owner.PostAsJsonAsync(Route, new { input.code, unitId = unit, sql = "SELECT 1" });
        sql.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var empty = await owner.GetFromJsonAsync<JsonElement>(Route);
        empty.GetProperty("items").GetArrayLength().ShouldBe(0);
        var catalog = empty.GetProperty("metrics").EnumerateArray().ToArray();
        catalog.Length.ShouldBe(2);
        foreach (var metric in catalog)
        {
            metric.GetProperty("english").GetString().ShouldNotBeNullOrWhiteSpace();
            metric.GetProperty("arabic").GetString().ShouldNotBeNullOrWhiteSpace();
            metric.GetProperty("version").GetInt32().ShouldBe(1);
            metric.GetProperty("dimension").GetString().ShouldBe("region");
        }
        using var save = await owner.PostAsJsonAsync(Route, input);
        save.EnsureSuccessStatusCode();
        var id = (await save.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var detail = $"{Route}/{id}";
        (await owner.GetStringAsync(detail + "/csv?revision=1")).ShouldContain(",1000,1000000000000,1000000000.000");
        var refresh = input with { version = 1, action = "refresh", text = fifty, metric = "posted-count-v1" };
        using var zero = await owner.PostAsJsonAsync(Route, refresh);
        zero.EnsureSuccessStatusCode();
        var refreshed = await owner.GetFromJsonAsync<JsonElement>(detail + "?revision=2");
        refreshed.GetProperty("groups").GetArrayLength().ShouldBe(50);
        refreshed.GetProperty("totalBaisa").GetInt64().ShouldBe(0L);
        var noRows = await owner.GetFromJsonAsync<JsonElement>(detail + "?revision=2&region=absent");
        noRows.GetProperty("groups").GetArrayLength().ShouldBe(0);

        const string special = "2026-06-01,مسقط,posted,OMR,1000\n2026-06-02,مسقط,posted,OMR,250\n2026-06-02,=x\"y,posted,OMR,500";
        using var replacement = await owner.PostAsJsonAsync(Route, refresh with { version = 2, text = special });
        replacement.EnsureSuccessStatusCode();
        var csv = await owner.GetStringAsync(detail + "/csv?revision=3");
        csv.ShouldContain("\"مسقط\",2,1250,1.250");
        csv.ShouldContain("\"'=x\"\"y\",1,500,0.500");
        csv.ShouldNotContain("PrivateMarker");
        var original = await owner.GetFromJsonAsync<JsonElement>(detail + "?revision=1");
        original.GetProperty("totalBaisa").GetInt64().ShouldBe(1_000_000_000_000L);
        original.GetProperty("from").GetString().ShouldBe("2026-06-01");

        await using var scope = factory.Services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var tenant = await provider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        provider.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
        var reports = provider.GetRequiredService<InsightDbContext>();
        var exports = await reports.Database.SqlQuery<int>(
            $"""SELECT count(*)::integer AS "Value" FROM insight."ReportEvents" WHERE "TenantId" = {tenantId} AND "RecordId" = {id} AND "ActorId" = {Guid.Parse(subject)} AND "Action" = 'export' """).SingleAsync();
        exports.ShouldBe(2);

        var audit = provider.GetRequiredService<AuditDbContext>();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var changes = audit.AuditRecords.AsNoTracking().Where(x => x.Source == "InsightDbContext");
        while (await changes.CountAsync(deadline.Token) < 8) await Task.Delay(75, deadline.Token);
        var payloads = await changes.Select(x => x.PayloadJson).ToListAsync(deadline.Token);
        payloads.ShouldAllBe(value => !value.Contains("PrivateMarker") && !value.Contains("SENSITIVE-CODE"));
        payloads.ShouldContain(value => value.Contains("****"));
    }

    [Fact]
    public async Task UnitFeedRequiresFreshReviewAndRunsOncePerDueTime()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        var tenantId = $"feed-{Guid.NewGuid().ToString("N")[..8]}";
        using var admin = await ProvisionAsync(root, tenantId);
        var unit = await UnitAsync(admin, await TypeAsync(admin));
        var config = factory.Services.GetRequiredService<IConfiguration>();
        var previous = config["Insight:FeedDirectory"];
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            config["Insight:FeedDirectory"] = directory.FullName;
            var stem = Path.Combine(directory.FullName, Feed.FileStem(tenantId, unit));
            await File.WriteAllTextAsync(stem + ".sales.csv", "2026-06-01,M,posted,OMR,1250", CancellationToken.None);
            await File.WriteAllTextAsync(stem + ".regions.csv", "M,Muscat", CancellationToken.None);
            var request = new { unitId = unit, code = "FEED", version = 0, action = "save", feed = true, intervalHours = 1,
                from = "2026-06-01", until = "2026-07-01", metric = "posted-omr-v1", dimension = "region", approval = (string?)null };
            using var preview = await admin.PostAsJsonAsync(Route, request);
            var approval = (await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("approval").GetString();
            var approved = request with { approval = approval };
            await File.WriteAllTextAsync(stem + ".regions.csv", "M,Sur", CancellationToken.None);
            (await admin.PostAsJsonAsync(Route, approved)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
            await File.WriteAllTextAsync(stem + ".regions.csv", "M,Muscat", CancellationToken.None);
            (await admin.PostAsJsonAsync(Route, approved)).EnsureSuccessStatusCode();
            (await admin.PostAsJsonAsync(Route, approved)).StatusCode.ShouldBe(HttpStatusCode.Conflict);
            await File.WriteAllTextAsync(stem + ".sales.csv", "2026-06-01,M,posted,OMR,2000", CancellationToken.None);

            await using var scope = factory.Services.CreateAsyncScope();
            var tenant = await scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
            var worker = factory.Services.GetServices<IHostedService>().OfType<ScheduleWorker>().Single();
            var due = TimeProvider.System.GetUtcNow().AddMinutes(62);
            await Task.WhenAll(worker.ScanAsync(tenant!, due, CancellationToken.None),
                worker.ScanAsync(tenant!, due, CancellationToken.None));
            await worker.ScanAsync(tenant!, due, CancellationToken.None);
            var item = (await admin.GetFromJsonAsync<JsonElement>(Route)).GetProperty("items")[0];
            item.GetProperty("version").GetInt32().ShouldBe(2);
            item.GetProperty("data").GetProperty("totalBaisa").GetInt64().ShouldBe(2000L);
            item.GetProperty("history")[0].GetProperty("action").GetString().ShouldBe("scheduled");
            await File.WriteAllTextAsync(stem + ".regions.csv", "M,Sur\nM,Muscat", CancellationToken.None);
            await worker.ScanAsync(tenant!, due.AddMinutes(65), CancellationToken.None);
            item = (await admin.GetFromJsonAsync<JsonElement>(Route)).GetProperty("items")[0];
            item.GetProperty("data").GetProperty("feed").GetProperty("fault").GetString().ShouldBe("mapping");
            item.GetProperty("data").GetProperty("feed").GetProperty("intervalHours").GetInt32().ShouldBe(0);
        }
        finally
        {
            config["Insight:FeedDirectory"] = previous;
            directory.Delete(true);
        }
    }

    [Fact]
    public async Task QueuedGrantRevocationStopsPendingSaveAndScheduledDelivery()
    {
        using var root = await _auth.CreateRootAdminClientAsync();
        var tenantId = $"queue-{Guid.NewGuid().ToString("N")[..8]}";
        using var admin = await ProvisionAsync(root, tenantId);
        var unit = await UnitAsync(admin, await TypeAsync(admin));
        var (client, ownerId) = await MemberAsync(admin, tenantId, reader: true, manager: true);
        using var owner = client;
        var grant = new { id = unit, userId = ownerId, permission = InsightPermissions.View,
            includeDescendants = false, validFromUtc = TimeProvider.System.GetUtcNow().AddDays(-1) };
        await PostIdAsync(admin, $"units/{unit}/grants", grant);
        var manage = await PostIdAsync(admin, $"units/{unit}/grants", grant with { permission = InsightPermissions.Manage });

        var config = factory.Services.GetRequiredService<IConfiguration>();
        var previous = config["Insight:FeedDirectory"];
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            config["Insight:FeedDirectory"] = directory.FullName;
            var stem = Path.Combine(directory.FullName, Feed.FileStem(tenantId, unit));
            await File.WriteAllTextAsync(stem + ".sales.csv", "2026-06-01,M,posted,OMR,1250", CancellationToken.None);
            await File.WriteAllTextAsync(stem + ".regions.csv", "M,Muscat", CancellationToken.None);
            var request = new { unitId = unit, code = "QUEUED", version = 0, action = "save", feed = true, intervalHours = 1,
                from = "2026-06-01", until = "2026-07-01", metric = "posted-omr-v1", dimension = "region", approval = (string?)null };
            using var preview = await owner.PostAsJsonAsync(Route, request);
            preview.EnsureSuccessStatusCode();
            var approval = (await preview.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("approval").GetString();
            (await owner.PostAsJsonAsync(Route, request with { approval = approval })).EnsureSuccessStatusCode();
            await File.WriteAllTextAsync(stem + ".sales.csv", "2026-06-01,M,posted,OMR,9000", CancellationToken.None);

            await using var scope = factory.Services.CreateAsyncScope();
            var provider = scope.ServiceProvider;
            var tenant = await provider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
            provider.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext = new MultiTenantContext<AppTenantInfo>(tenant);
            var db = provider.GetRequiredService<InsightDbContext>();
            var worker = provider.GetServices<IHostedService>().OfType<ScheduleWorker>().Single();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            var ct = deadline.Token;
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await Records.LockScopeAsync(db, tenantId, ct);
            // Queue the real organization writer first. Observe waiters in PostgreSQL instead of
            // assuming a particular request startup time or relying on a fixed sleep.
            var revoke = admin.PostAsync($"/api/v1/organizations/units/{unit}/grants/{manage}/revoke", null, ct);
            await WaitForWritersAsync(db, 1, ct);
            async Task CheckRejectedSaveAsync()
            {
                using var rejected = await owner.PostAsJsonAsync(Route, NewRecord("Rejected", unit), ct);
                rejected.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            }
            var scheduled = worker.ScanAsync(tenant!, TimeProvider.System.GetUtcNow().AddHours(2), ct);
            async Task ReleaseQueueAsync()
            {
                await WaitForWritersAsync(db, 3, ct);
                await transaction.CommitAsync(ct);
            }
            await Task.WhenAll(revoke, CheckRejectedSaveAsync(), scheduled, ReleaseQueueAsync());
            using var revoked = await revoke;
            revoked.EnsureSuccessStatusCode();
            var items = (await owner.GetFromJsonAsync<JsonElement>(Route, ct)).GetProperty("items");
            items.GetArrayLength().ShouldBe(1);
            var snapshot = items[0].GetProperty("data");
            snapshot.GetProperty("totalBaisa").GetInt64().ShouldBe(1250L);
            snapshot.GetProperty("feed").GetProperty("fault").GetString().ShouldBe("denied");
            snapshot.GetProperty("feed").GetProperty("intervalHours").GetInt32().ShouldBe(0);
        }
        finally
        {
            config["Insight:FeedDirectory"] = previous;
            directory.Delete(true);
        }
    }

    private static async Task WaitForWritersAsync(InsightDbContext db, int count, CancellationToken ct)
    {
        const string sql = """
            SELECT COUNT(*)::int AS "Value"
            FROM pg_locks holder JOIN pg_locks waiter USING (locktype, database, classid, objid, objsubid)
            WHERE holder.pid = pg_backend_pid() AND holder.locktype = 'advisory'
              AND holder.granted AND NOT waiter.granted
            """;
        while (await db.Database.SqlQueryRaw<int>(sql).SingleAsync(ct) < count)
            await Task.Delay(40, ct);
    }

    private static object NewRecord(string label, Guid unitId = default) => new
    {
        unitId, code = "P1", version = 0, action = "save", from = "2026-06-01", until = "2026-07-01",
        metric = "posted-omr-v1", dimension = "region",
        text = $"2026-06-03,{label},posted,OMR,1250\n2026-06-03,Hidden,draft,OMR,9000"
    };

    private static async Task AssertDeniedAsync(HttpClient client, HttpStatusCode status)
    {
        using var read = await client.GetAsync(Route);
        read.StatusCode.ShouldBe(status);
        using var write = await client.PostAsJsonAsync(Route, NewRecord("Restricted"));
        write.StatusCode.ShouldBe(status);
    }

    private async Task<(HttpClient Client, Guid Id)> MemberAsync(HttpClient admin, string tenantId, bool reader = false, bool manager = false)
    {
        string name = "member" + Guid.NewGuid().ToString("N")[..10];
        string email = $"{name}@example.com";
        using var registration = await admin.PostAsJsonAsync($"{TestConstants.IdentityBasePath}/register",
            new
            {
                firstName = name, lastName = "Member", userName = name, email,
                password = TestConstants.DefaultPassword, confirmPassword = TestConstants.DefaultPassword
            });
        registration.EnsureSuccessStatusCode();
        using var scope = factory.Services.CreateScope();
        var tenant = await scope.ServiceProvider.GetRequiredService<IMultiTenantStore<AppTenantInfo>>().GetAsync(tenantId);
        scope.ServiceProvider.GetRequiredService<IMultiTenantContextSetter>().MultiTenantContext =
            new MultiTenantContext<AppTenantInfo>(tenant);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<GhaylUser>>();
        var member = await users.FindByEmailAsync(email);
        member!.EmailConfirmed = true;
        (await users.UpdateAsync(member)).Succeeded.ShouldBeTrue();
        if (reader)
        {
            var roles = scope.ServiceProvider.GetRequiredService<RoleManager<GhaylRole>>();
            var role = new GhaylRole($"reader-{name}");
            (await roles.CreateAsync(role)).Succeeded.ShouldBeTrue();
            (await roles.AddClaimAsync(role, new Claim(ClaimConstants.Permission, InsightPermissions.View))).Succeeded.ShouldBeTrue();
            if (manager)
                (await roles.AddClaimAsync(role, new Claim(ClaimConstants.Permission, InsightPermissions.Manage))).Succeeded.ShouldBeTrue();
            (await users.AddToRoleAsync(member, role.Name!)).Succeeded.ShouldBeTrue();
        }
        return (await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenantId), Guid.Parse(member.Id));
    }

    private async Task<HttpClient> ProvisionAsync(HttpClient root, string tenantId)
    {
        string email = $"{tenantId}-admin@tenant.com";
        using var result = await root.PostAsJsonAsync(TestConstants.TenantsBasePath, new
        {
            id = tenantId, name = $"Tenant {tenantId}", connectionString = (string?)null,
            adminEmail = email, adminPassword = TestConstants.DefaultPassword, issuer = $"{tenantId}.issuer"
        });
        result.StatusCode.ShouldBe(HttpStatusCode.Created);
        await TenantProvisioningWait.WaitForProvisioningAsync(root, tenantId);
        return await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenantId);
    }
}
