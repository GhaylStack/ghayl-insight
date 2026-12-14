using GhaylInsight.Modules.Catalog.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Catalog.Contracts.v1.Products;

public sealed record GetProductByIdQuery(Guid ProductId) : IQuery<ProductDto>;
