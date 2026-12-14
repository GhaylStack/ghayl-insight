using GhaylInsight.Framework.Shared.Persistence;
using GhaylInsight.Modules.Tickets.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Tickets.Contracts.v1.Tickets;

public sealed record ListTrashedTicketsQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<TicketDto>>;
