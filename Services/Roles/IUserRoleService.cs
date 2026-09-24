using team_6_dotnet.Models.Roles;

namespace team_6_dotnet.Services.Roles;

/// <summary>
/// Manages role assignments for primitive user IDs. Persistence is supplied by
/// <see cref="IRolePersistence"/>.
/// </summary>
public interface IUserRoleService
{
    /// <summary>Returns the roles currently assigned to the user ID.</summary>
    Task<IReadOnlyList<Role>> GetRolesForUserAsync(
        int userId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the user IDs currently assigned to the role.</summary>
    Task<IReadOnlyList<int>> GetUsersForRoleAsync(
        int roleId,
        CancellationToken cancellationToken = default);

    /// <summary>Assigns an active role to a user ID.</summary>
    Task AssignRoleAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default);

    /// <summary>Revokes an existing role assignment from a user ID.</summary>
    Task RevokeRoleAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default);

    /// <summary>Returns whether the user ID has the role assigned.</summary>
    Task<bool> HasRoleAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default);
}
