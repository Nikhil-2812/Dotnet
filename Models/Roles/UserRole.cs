namespace team_6_dotnet.Models.Roles;

/// <summary>
/// Assignment of a role to a user ID. Users module owns the User entity; this module stores the ID only.
/// </summary>
public class UserRole
{
    public int Id { get; set; }

    /// <summary>User ID from the Users module (not yet present).</summary>
    public int UserId { get; set; }

    public int RoleId { get; set; }
}
