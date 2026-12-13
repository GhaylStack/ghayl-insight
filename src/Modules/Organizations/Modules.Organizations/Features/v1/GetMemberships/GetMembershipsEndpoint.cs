using GhaylInsight.Framework.Shared.Identity.Authorization;
using GhaylInsight.Modules.Organizations.Contracts.Authorization;
using GhaylInsight.Modules.Organizations.Contracts.v1;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylInsight.Modules.Organizations.Features.v1.GetMemberships;

public static class GetMembershipsEndpoint
{
    internal static RouteHandlerBuilder MapGetMembershipsEndpoint(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/units/{id:guid}/memberships", async (Guid id, IMediator mediator, CancellationToken ct) =>
            Results.Ok(await mediator.Send(new GetMembershipsQuery(id), ct).ConfigureAwait(false)))
            .WithName("GetMemberships").RequirePermission(OrganizationsPermissions.ManageMembers);
}
