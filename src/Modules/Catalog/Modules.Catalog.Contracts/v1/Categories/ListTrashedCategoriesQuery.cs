using GhaylInsight.Framework.Shared.Persistence;
using GhaylInsight.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Catalog.Contracts.v1.Categories;

public sealed record ListTrashedCategoriesQuery(int PageNumber = 1, int PageSize = 20)
    : IQuery<PagedResponse<CategoryDto>>;
