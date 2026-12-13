using GhaylInsight.Framework.Core.Domain;
using GhaylInsight.Modules.Tickets.Contracts.Dtos;

namespace GhaylInsight.Modules.Tickets.Domain.Events;

public sealed record TicketStatusChangedDomainEvent(
    Guid TicketId,
    TicketStatus PreviousStatus,
    TicketStatus NewStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
