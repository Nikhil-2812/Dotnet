namespace team_6_dotnet.Services.Authorization;

public static class PermissionCodes
{
    public const string DashboardView = "Dashboard.Dashboard.View";
    public const string AssetView = "Inventory.Asset.View";
    public const string AssetManage = "Inventory.Asset.Manage";
    public const string CategoryView = "Inventory.Category.View";
    public const string CategoryManage = "Inventory.Category.Manage";
    public const string UserManage = "Users.User.Manage";
    public const string UserRoleManage = "Users.UserRole.Manage";
    public const string RoleManage = "Roles.Role.Manage";
    public const string OrganisationManage = "Organisation.Organisation.Manage";
    public const string ReportView = "Reports.Report.View";
    public const string AuditView = "Audit.Log.View";
    public const string MaintenanceView = "Maintenance.Record.View";
    public const string MaintenanceManage = "Maintenance.Record.Manage";
    public const string TestEmail = "Notifications.Email.Test";

    public static IReadOnlyList<string> All { get; } =
    [
        DashboardView,
        AssetView,
        AssetManage,
        CategoryView,
        CategoryManage,
        UserManage,
        UserRoleManage,
        RoleManage,
        OrganisationManage,
        ReportView,
        AuditView,
        MaintenanceView,
        MaintenanceManage,
        TestEmail
    ];
}
