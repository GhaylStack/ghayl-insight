using GhaylInsight.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Multitenancy.Contracts.v1.GetTenantTheme;

public sealed record GetTenantThemeQuery : IQuery<TenantThemeDto>;