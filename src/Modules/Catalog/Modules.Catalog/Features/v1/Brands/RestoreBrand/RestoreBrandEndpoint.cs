using GhaylInsight.Framework.Shared.Identity.Authorization;
using GhaylInsight.Framework.Web.Idempotency;
using GhaylInsight.Modules.Catalog.Contracts.Authorization;
using GhaylInsight.Modules.Catalog.Contracts.v1.Brands;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylInsight.Modules.Catalog.Features.v1.Brands.RestoreBrand;

public static class RestoreBrandEndpoint
{
    internal static RouteHandlerBuilder MapRestoreBrandEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/brands/{brandId:guid}/restore",
                async (Guid brandId, IMediator mediator, CancellationToken ct) =>
                    Results.Ok(await mediator.Send(new RestoreBrandCommand(brandId), ct)))
            .WithName("RestoreBrand")
            .WithSummary("Restore a soft-deleted brand")
            .RequirePermission(CatalogPermissions.Brands.Restore)
            .WithIdempotency();
    }
}
