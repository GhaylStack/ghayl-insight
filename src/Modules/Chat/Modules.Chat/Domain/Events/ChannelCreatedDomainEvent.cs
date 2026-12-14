using GhaylInsight.Framework.Core.Domain;
using GhaylInsight.Modules.Chat.Contracts.v1.DTOs;

namespace GhaylInsight.Modules.Chat.Domain.Events;

public sealed record ChannelCreatedDomainEvent(
    Guid ChannelId,
    ChannelType Type,
    string? Name,
    string CreatedByUserId,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
