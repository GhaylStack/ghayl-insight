using GhaylInsight.Framework.Shared.Identity.Authorization;
using GhaylInsight.Modules.Webhooks.Contracts.Authorization;
using GhaylInsight.Modules.Webhooks.Contracts.v1.TestWebhookSubscription;
using Mediator;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace GhaylInsight.Modules.Webhooks.Features.v1.TestWebhookSubscription;

public static class TestWebhookSubscriptionEndpoint
{
    internal static RouteHandlerBuilder MapTestWebhookSubscriptionEndpoint(this IEndpointRouteBuilder endpoints)
    {
        return endpoints.MapPost("/subscriptions/{id:guid}/test", async (
            Guid id,
            IMediator mediator,
            CancellationToken ct) =>
        {
            var success = await mediator.Send(new TestWebhookSubscriptionCommand(id), ct);
            return TypedResults.Ok(new { Success = success });
        })
        .WithName("TestWebhookSubscription")
        .WithSummary("Send a test event to a webhook subscription")
        .RequirePermission(WebhooksPermissions.Subscriptions.Test);
    }
}
