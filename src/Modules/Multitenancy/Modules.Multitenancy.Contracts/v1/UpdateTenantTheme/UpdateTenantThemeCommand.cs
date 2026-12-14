using GhaylInsight.Modules.Multitenancy.Contracts.Dtos;
using Mediator;

namespace GhaylInsight.Modules.Multitenancy.Contracts.v1.UpdateTenantTheme;

public sealed record UpdateTenantThemeCommand(TenantThemeDto Theme) : ICommand;