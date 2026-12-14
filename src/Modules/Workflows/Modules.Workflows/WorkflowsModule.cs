using Asp.Versioning;
using GhaylInsight.Framework.Persistence;
using GhaylInsight.Framework.Shared.Constants;
using GhaylInsight.Framework.Web.Modules;
using GhaylInsight.Modules.Files.Contracts;
using GhaylInsight.Modules.Organizations.Contracts;
using GhaylInsight.Modules.Workflows.Contracts;
using GhaylInsight.Modules.Workflows.Data;
using GhaylInsight.Modules.Workflows.Features;
using GhaylInsight.Modules.Workflows.Features.v1.SaveWorkflowVersion;
using GhaylInsight.Modules.Workflows.Features.v1.ActivateWorkflowVersion;
using GhaylInsight.Modules.Workflows.Features.v1.CreateWorkflowRequest;
using GhaylInsight.Modules.Workflows.Features.v1.ActOnWorkflow;
using GhaylInsight.Modules.Workflows.Features.v1.GrantWorkflowDelegation;
using GhaylInsight.Modules.Workflows.Features.v1.RevokeWorkflowDelegation;
using GhaylInsight.Modules.Workflows.Features.v1.AttachWorkflowFile;
using GhaylInsight.Modules.Workflows.Features.v1.ListWorkflowDefinitions;
using GhaylInsight.Modules.Workflows.Features.v1.ListMyWorkflowRequests;
using GhaylInsight.Modules.Workflows.Features.v1.ListWorkflowUnits;
using GhaylInsight.Modules.Workflows.Features.v1.ListWorkflowTasks;
using GhaylInsight.Modules.Workflows.Features.v1.GetWorkflowRequest;
using GhaylInsight.Modules.Workflows.Features.v1.ListWorkflowDelegations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

[assembly: GhaylModule(typeof(GhaylInsight.Modules.Workflows.WorkflowsModule), 910)]

namespace GhaylInsight.Modules.Workflows;

public sealed class WorkflowsModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        PermissionConstants.Register(WorkflowPermissions.All);
        builder.Services.AddSingleton<IOrganizationScopePermissions, WorkflowScopePermissions>();
        builder.Services.AddScoped<IFileAccessPolicy, WorkflowFilePolicy>();
        builder.Services.AddHeroDbContext<WorkflowsDbContext>();
        builder.Services.AddScoped<IDbInitializer, WorkflowsDbInitializer>();
        builder.Services.AddScoped<WorkflowAccess>();
        builder.Services.AddScoped<WorkflowWriter>();
        builder.Services.AddHealthChecks().AddDbContextCheck<WorkflowsDbContext>("db:workflows");
    }

    public void ConfigureMiddleware(IApplicationBuilder app) { }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versions = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/workflows")
            .WithTags("Workflows").WithApiVersionSet(versions).RequireAuthorization();
        group.MapCreateWorkflowVersionEndpoint();
        group.MapSetActiveWorkflowVersionEndpoint();
        group.MapCreateWorkflowRequestEndpoint();
        group.MapSetWorkflowDecisionEndpoint();
        group.MapCreateWorkflowDelegationEndpoint();
        group.MapDeleteWorkflowDelegationEndpoint();
        group.MapAddWorkflowFileEndpoint();
        group.MapListWorkflowDefinitionsEndpoint();
        group.MapListMyWorkflowRequestsEndpoint();
        group.MapListWorkflowTasksEndpoint();
        group.MapListWorkflowUnitsEndpoint();
        group.MapGetWorkflowRequestEndpoint();
        group.MapListWorkflowDelegationsEndpoint();
    }
}

internal sealed class WorkflowScopePermissions : IOrganizationScopePermissions
{
    public IReadOnlyCollection<string> Permissions { get; } = WorkflowPermissions.All.Select(p => p.Name).ToArray();
}
