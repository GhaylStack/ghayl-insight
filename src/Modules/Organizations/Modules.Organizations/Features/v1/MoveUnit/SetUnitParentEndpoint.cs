using GhaylInsight.Framework.Shared.Identity.Authorization;
using GhaylInsight.Modules.Organizations.Contracts.Authorization;
using GhaylInsight.Modules.Organizations.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylInsight.Modules.Organizations.Features.v1.MoveUnit;

public static class SetUnitParentEndpoint
{
    internal static RouteHandlerBuilder MapSetUnitParentEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/units/{id:guid}/parent", async (Guid id, MoveUnitCommand command, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(command with { Id = id }, ct).ConfigureAwait(false)))
            .WithName("SetUnitParent").RequirePermission(OrganizationsPermissions.ManageHierarchy);
}
