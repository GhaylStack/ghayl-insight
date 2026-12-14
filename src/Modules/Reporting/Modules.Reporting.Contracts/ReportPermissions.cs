using GhaylInsight.Framework.Shared.Constants;

namespace GhaylInsight.Modules.Reporting.Contracts;

public static class ReportPermissions
{
    public const string View = "Permissions.Reporting.View";
    public const string Export = "Permissions.Reporting.Export";
    public static IReadOnlyList<GhaylPermission> All { get; } = [new("View authorized reports","View","Reporting"),new("Export authorized reports","Export","Reporting")];
}
