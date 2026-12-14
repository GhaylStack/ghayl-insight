namespace GhaylInsight.Modules.Organizations.Contracts;

/// <summary>Checks a named subject in an already resolved tenant, including a background job scope.</summary>
public interface IOrganizationDuty
{
    /// <summary>Recheck the active account and current scope without requiring a duty assignment.</summary>
    Task<bool> HasJobScopeAsync(string tenantId, Guid userId, Guid unitId, string permission, CancellationToken cancellationToken = default);

    Task<bool> IsEligibleAsync(string tenantId, Guid userId, Guid unitId, string permission, CancellationToken cancellationToken = default);
}
