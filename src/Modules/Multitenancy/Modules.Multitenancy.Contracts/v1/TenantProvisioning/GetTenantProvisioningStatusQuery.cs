using GhaylInsight.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Multitenancy.Contracts.v1.TenantProvisioning;

public sealed record GetTenantProvisioningStatusQuery(string TenantId) : IQuery<TenantProvisioningStatusDto>;