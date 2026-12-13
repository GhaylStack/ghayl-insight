using GhaylInsight.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Catalog.Contracts.v1.Brands;

public sealed record GetBrandByIdQuery(Guid BrandId) : IQuery<BrandDto>;
