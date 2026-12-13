using static Integration.Tests.Infrastructure.OrganizationScenario;
using System.Security.Claims;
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
        (await first.GetStringAsync(Route)).ShouldContain("invalid");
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

    private async Task<(HttpClient Client, Guid Id)> MemberAsync(HttpClient admin, string tenantId, bool reader = false)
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
