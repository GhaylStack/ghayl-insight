using GhaylInsight.Framework.Shared.Persistence;
using GhaylInsight.Modules.Billing.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Billing.Contracts.v1.Wallets;

public sealed record GetMyTopupRequestsQuery(
    TopupRequestStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20) : IQuery<PagedResponse<TopupRequestDto>>;
