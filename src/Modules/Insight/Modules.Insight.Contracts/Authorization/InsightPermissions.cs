using GhaylInsight.Framework.Shared.Constants;

namespace GhaylInsight.Modules.Insight.Contracts.Authorization;

public static class InsightPermissions
{
    private const string Resource = "Insight.Records";
    public const string View = "Permissions." + Resource + ".View";
    public const string Manage = "Permissions." + Resource + ".Manage";
    public static IReadOnlyList<GhaylPermission> All { get; } =
    [
        new("View Insight records", ActionConstants.View, Resource),
        new("Manage Insight records", "Manage", Resource)
    ];
}
