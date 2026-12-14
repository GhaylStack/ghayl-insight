using GhaylInsight.Modules.Tickets.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Tickets.Contracts.v1.Tickets;

public sealed record GetTicketByIdQuery(Guid TicketId) : IQuery<TicketDto>;
