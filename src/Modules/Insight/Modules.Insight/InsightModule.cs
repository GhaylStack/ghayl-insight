using GhaylInsight.Modules.Auditing.Contracts;
using GhaylInsight.Modules.Organizations.Contracts;
using Asp.Versioning;
using GhaylInsight.Framework.Persistence;
using GhaylInsight.Framework.Shared.Constants;
using GhaylInsight.Framework.Shared.Identity.Authorization;
using GhaylInsight.Framework.Web.Modules;
using GhaylInsight.Modules.Insight.Contracts.Authorization;
using GhaylInsight.Modules.Insight.Data;
using GhaylInsight.Modules.Insight.Features.v1;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Insight.Tests")]
[assembly: InternalsVisibleTo("Integration.Tests")]
[assembly: GhaylModule(typeof(GhaylInsight.Modules.Insight.InsightModule), 1800)]

namespace GhaylInsight.Modules.Insight;

public sealed class InsightModule : IModule
{
    public void ConfigureServices(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        PermissionConstants.Register(InsightPermissions.All);
        builder.Services.AddSingleton<IOrganizationScopePermissions, InsightScope>();
        builder.Services.AddHeroDbContext<InsightDbContext>();
        builder.Services.AddScoped<IDbInitializer, InsightDbInitializer>();
        builder.Services.AddSingleton<Feed>();
        builder.Services.AddHostedService<ScheduleWorker>();
    }

    public void ConfigureMiddleware(IApplicationBuilder app)
    {
        // No module-specific middleware.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var versions = endpoints.NewApiVersionSet().HasApiVersion(new ApiVersion(1)).ReportApiVersions().Build();
        var group = endpoints.MapGroup("api/v{version:apiVersion}/insight")
            .WithTags("Insight")
            .NoAuditBody()
            .WithApiVersionSet(versions)
            .RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            http.Response.Headers.CacheControl = "no-store";
            if (http.User.HasClaim(c => c.Type == ClaimConstants.ActorSubject)) return Results.Forbid();
            return await next(context).ConfigureAwait(false);
        });

        group.MapGet("/records", Records.ListAsync).WithName("ListInsightRecords")
            .RequirePermission(InsightPermissions.View);
        group.MapGet("/records/{id:guid}", Records.SnapshotAsync).WithName("ReadInsightSnapshot")
            .RequirePermission(InsightPermissions.View);
        group.MapGet("/records/{id:guid}/csv", Records.ExportAsync).WithName("ExportInsightRecord")
            .RequirePermission(InsightPermissions.View);
        group.MapPost("/records", Records.SaveAsync).WithName("SaveInsightRecord")
            .RequirePermission(InsightPermissions.View)
            .RequirePermission(InsightPermissions.Manage);
    }
}

internal sealed class InsightScope : IOrganizationScopePermissions
{
    public IReadOnlyCollection<string> Permissions { get; } = [InsightPermissions.View, InsightPermissions.Manage];
}
