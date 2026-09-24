namespace team_6_dotnet.Models.Roles;

/// <summary>
/// Resource-level permission identified by Module, Resource, and Action.
/// Example code: Inventory.Asset.Assign.
/// </summary>
public class Permission
{
    public int Id { get; set; }

    public string Module { get; set; } = string.Empty;

    public string Resource { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }
}
