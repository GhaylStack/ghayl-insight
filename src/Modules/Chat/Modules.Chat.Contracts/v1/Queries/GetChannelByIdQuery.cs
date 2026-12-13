using GhaylInsight.Modules.Chat.Contracts.v1.DTOs;
using Mediator;

namespace GhaylInsight.Modules.Chat.Contracts.v1.Queries;

public sealed record GetChannelByIdQuery(Guid ChannelId) : IQuery<ChannelDto>;
