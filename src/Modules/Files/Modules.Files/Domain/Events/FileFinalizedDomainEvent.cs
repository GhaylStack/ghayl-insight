using GhaylInsight.Framework.Core.Domain;
using GhaylInsight.Modules.Files.Contracts.v1.DTOs;

namespace GhaylInsight.Modules.Files.Domain.Events;

public sealed record FileFinalizedDomainEvent(
    Guid FileAssetId,
    string OwnerType,
    Guid? OwnerId,
    FileAssetStatus FinalStatus,
    Guid EventId,
    DateTimeOffset OccurredOnUtc) : DomainEvent(EventId, OccurredOnUtc);
