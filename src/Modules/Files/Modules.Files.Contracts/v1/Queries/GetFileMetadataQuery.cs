using GhaylInsight.Modules.Files.Contracts.v1.DTOs;
using Mediator;

namespace GhaylInsight.Modules.Files.Contracts.v1.Queries;

public sealed record GetFileMetadataQuery(Guid FileAssetId) : IQuery<FileAssetDto>;
