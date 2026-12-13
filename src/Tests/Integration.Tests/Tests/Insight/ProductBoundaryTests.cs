using static Integration.Tests.Infrastructure.OrganizationScenario;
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
        using var basic = await MemberAsync(first, tenantId);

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

    private async Task<HttpClient> MemberAsync(HttpClient admin, string tenantId)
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
        return await _auth.CreateAuthenticatedClientAsync(email, TestConstants.DefaultPassword, tenantId);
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
