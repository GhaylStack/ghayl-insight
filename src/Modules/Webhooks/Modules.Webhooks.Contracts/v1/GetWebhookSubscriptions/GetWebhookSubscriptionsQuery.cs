using GhaylInsight.Framework.Shared.Persistence;
using GhaylInsight.Modules.Webhooks.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Webhooks.Contracts.v1.GetWebhookSubscriptions;

public sealed record GetWebhookSubscriptionsQuery(int PageNumber = 1, int PageSize = 10)
    : IQuery<PagedResponse<WebhookSubscriptionDto>>;
