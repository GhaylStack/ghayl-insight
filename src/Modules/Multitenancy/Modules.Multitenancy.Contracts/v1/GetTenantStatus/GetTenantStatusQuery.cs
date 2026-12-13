using GhaylInsight.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Multitenancy.Contracts.v1.GetTenantStatus;

public sealed record GetTenantStatusQuery(string TenantId) : IQuery<TenantStatusDto>;