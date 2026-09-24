namespace team_6_dotnet.Models.Roles;

/// <summary>
/// Many-to-many link between a role and a permission. Both types are owned by this module.
/// </summary>
public class RolePermission
{
    public int Id { get; set; }

    public int RoleId { get; set; }

    public int PermissionId { get; set; }
}
