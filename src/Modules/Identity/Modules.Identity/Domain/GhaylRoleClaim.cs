using Microsoft.AspNetCore.Identity;

namespace GhaylInsight.Modules.Identity.Domain;

[GhaylInsight.Framework.Core.StoredName("FshRoleClaim")]
public class GhaylRoleClaim : IdentityRoleClaim<string>
{
    public string? CreatedBy { get; init; }
    public DateTimeOffset CreatedOn { get; init; }
}