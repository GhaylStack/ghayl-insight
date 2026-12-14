using GhaylInsight.Modules.Reporting.Contracts;
using GhaylInsight.Modules.Organizations.Reporting;
using GhaylInsight.Modules.Organizations.Features.v1.RevokeScopeGrant;
using GhaylInsight.Modules.Organizations.Features.v1.AddScopeGrant;
using GhaylInsight.Modules.Organizations.Features.v1.EndMembership;
using GhaylInsight.Modules.Organizations.Features.v1.AddMembership;
using GhaylInsight.Modules.Organizations.Features.v1.SetUnitActivity;
using GhaylInsight.Modules.Organizations.Features.v1.MoveUnit;
using GhaylInsight.Modules.Organizations.Features.v1.UpdateUnit;
using GhaylInsight.Modules.Organizations.Features.v1.CreateUnit;
using GhaylInsight.Modules.Organizations.Features.v1.SaveUnitType;
using GhaylInsight.Modules.Organizations.Features.v1.GetUnitHistory;
using GhaylInsight.Modules.Organizations.Features.v1.GetScopeGrants;
using GhaylInsight.Modules.Organizations.Features.v1.GetMemberships;
using GhaylInsight.Modules.Organizations.Features.v1.GetUnit;
using GhaylInsight.Modules.Organizations.Features.v1.GetUnitTree;
using GhaylInsight.Modules.Organizations.Features.v1.SearchUnits;
using GhaylInsight.Modules.Organizations.Features.v1.ListUnitTypes;
using GhaylInsight.Modules.Organizations.Features.v1.GetOrganizationCapabilities;
using Asp.Versioning;
using GhaylInsight.Framework.Persistence;
using GhaylInsight.Framework.Shared.Constants;
using GhaylInsight.Framework.Web.Modules;
using GhaylInsight.Modules.Organizations.Authorization;
using GhaylInsight.Modules.Organizations.Contracts;
using GhaylInsight.Modules.Organizations.Contracts.Authorization;
using GhaylInsight.Modules.Organizations.Data;
using GhaylInsight.Modules.Organizations.Features;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylInsight.Modules.Organizations.OrganizationsModule), 900)]

namespace GhaylInsight.Modules.Organizations;

public sealed class OrganizationsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddScoped<IReportDirectoryScope, DirectoryScope>();
        PermissionConstants.Register(OrganizationsPermissions.All);
        builder.Services.AddHeroDbContext<OrganizationsDbContext>();
        builder.Services.AddScoped<IDbInitializer, OrganizationsDbInitializer>();
        builder.Services.AddScoped<OrganizationAccess>();
        builder.Services.AddScoped<IOrganizationAccess>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationDuty>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<IOrganizationParticipants>(sp => sp.GetRequiredService<OrganizationAccess>());
        builder.Services.AddScoped<OrganizationWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<OrganizationsDbContext>("db:organizations");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versionSet = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/organizations")
            .WithTags("Organizations").WithApiVersionSet(versionSet).RequireAuthorization();

        group.MapGetOrganizationCapabilitiesEndpoint();
        group.MapListUnitTypesEndpoint();
        group.MapSearchUnitsEndpoint();
        group.MapGetUnitTreeEndpoint();
        group.MapGetUnitEndpoint();
        group.MapGetMembershipsEndpoint();
        group.MapGetScopeGrantsEndpoint();
        group.MapGetUnitHistoryEndpoint();
        group.MapSetUnitTypeEndpoint();
        group.MapCreateUnitEndpoint();
        group.MapUpdateUnitEndpoint();
        group.MapSetUnitParentEndpoint();
        group.MapSetUnitActivityEndpoint();
        group.MapAddMembershipEndpoint();
        group.MapEndMembershipEndpoint();
        group.MapAddScopeGrantEndpoint();
        group.MapRevokeScopeGrantEndpoint();
    }
}
