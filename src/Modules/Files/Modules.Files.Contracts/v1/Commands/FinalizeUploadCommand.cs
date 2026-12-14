using GhaylInsight.Modules.Files.Contracts.v1.DTOs;
using Mediator;

namespace GhaylInsight.Modules.Files.Contracts.v1.Commands;

public sealed record FinalizeUploadCommand(Guid FileAssetId) : ICommand<FileAssetDto>;
