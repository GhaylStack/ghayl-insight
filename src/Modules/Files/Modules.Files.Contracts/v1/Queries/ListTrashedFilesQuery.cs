using GhaylInsight.Framework.Shared.Persistence;
using GhaylInsight.Modules.Files.Contracts.v1.DTOs;
using Mediator;

namespace GhaylInsight.Modules.Files.Contracts.v1.Queries;

public sealed record ListTrashedFilesQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<FileAssetDto>>;
