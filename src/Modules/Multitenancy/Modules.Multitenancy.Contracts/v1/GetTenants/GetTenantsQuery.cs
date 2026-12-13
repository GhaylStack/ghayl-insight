using GhaylInsight.Framework.Shared.Persistence;
using GhaylInsight.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Multitenancy.Contracts.v1.GetTenants;

public sealed class GetTenantsQuery : IPagedQuery, IQuery<PagedResponse<TenantDto>>
{
    public int? PageNumber { get; set; }

    public int? PageSize { get; set; }

    public string? Sort { get; set; }
}