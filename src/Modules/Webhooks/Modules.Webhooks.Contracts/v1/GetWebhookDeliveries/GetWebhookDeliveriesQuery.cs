using GhaylInsight.Framework.Shared.Persistence;
using GhaylInsight.Modules.Webhooks.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Webhooks.Contracts.v1.GetWebhookDeliveries;

public sealed record GetWebhookDeliveriesQuery(Guid SubscriptionId, int PageNumber = 1, int PageSize = 10)
    : IQuery<PagedResponse<WebhookDeliveryDto>>;
