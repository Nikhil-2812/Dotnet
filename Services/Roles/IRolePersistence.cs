using team_6_dotnet.Models.Roles;

namespace team_6_dotnet.Services.Roles;

/// <summary>
/// Persistence port for Role &amp; Permission Management.
/// A later adapter should implement this against storage; this module does not depend on
/// Entity Framework, a DbContext, SQL types, or a specific database.
/// Implementations store and retrieve domain models only. Business validation belongs in the service layer.
/// </summary>
public interface IRolePersistence
{
    /// <summary>Returns the role with the given identifier, or null if it does not exist.</summary>
    Task<Role?> GetRoleByIdAsync(int roleId, CancellationToken cancellationToken = default);

    /// <summary>Returns all stored roles.</summary>
    Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>Inserts a role and returns the persisted model, including any generated identifier.</summary>
    Task<Role> CreateRoleAsync(Role role, CancellationToken cancellationToken = default);

    /// <summary>Updates an existing role and returns the persisted model.</summary>
    Task<Role> UpdateRoleAsync(Role role, CancellationToken cancellationToken = default);

    /// <summary>Returns the permission with the given identifier, or null if it does not exist.</summary>
    Task<Permission?> GetPermissionByIdAsync(int permissionId, CancellationToken cancellationToken = default);

    /// <summary>Returns all stored permissions.</summary>
    Task<IReadOnlyList<Permission>> GetPermissionsAsync(CancellationToken cancellationToken = default);

    /// <summary>Inserts a permission and returns the persisted model, including any generated identifier.</summary>
    Task<Permission> CreatePermissionAsync(Permission permission, CancellationToken cancellationToken = default);

    /// <summary>Updates an existing permission and returns the persisted model.</summary>
    Task<Permission> UpdatePermissionAsync(Permission permission, CancellationToken cancellationToken = default);

    /// <summary>Returns true when the role already has the given permission assigned.</summary>
    Task<bool> RolePermissionExistsAsync(int roleId, int permissionId, CancellationToken cancellationToken = default);

    /// <summary>Inserts a role-permission link and returns the persisted model, including any generated identifier.</summary>
    Task<RolePermission> AddRolePermissionAsync(RolePermission rolePermission, CancellationToken cancellationToken = default);

    /// <summary>Removes the role-permission link when it exists. No-op if the relationship is not stored.</summary>
    Task RemoveRolePermissionAsync(int roleId, int permissionId, CancellationToken cancellationToken = default);

    /// <summary>Returns permissions currently assigned to the role.</summary>
    Task<IReadOnlyList<Permission>> GetPermissionsForRoleAsync(int roleId, CancellationToken cancellationToken = default);

    /// <summary>Returns true when the user already has the given role assigned.</summary>
    Task<bool> UserRoleExistsAsync(int userId, int roleId, CancellationToken cancellationToken = default);

    /// <summary>Inserts a user-role link and returns the persisted model, including any generated identifier.</summary>
    Task<UserRole> AddUserRoleAsync(UserRole userRole, CancellationToken cancellationToken = default);

    /// <summary>Removes the user-role link when it exists. No-op if the relationship is not stored.</summary>
    Task RemoveUserRoleAsync(int userId, int roleId, CancellationToken cancellationToken = default);

    /// <summary>Returns roles currently assigned to the user ID. Users remain identified by primitive int only.</summary>
    Task<IReadOnlyList<Role>> GetRolesForUserAsync(int userId, CancellationToken cancellationToken = default);

    /// <summary>Returns user IDs currently assigned to the role.</summary>
    Task<IReadOnlyList<int>> GetUsersForRoleAsync(int roleId, CancellationToken cancellationToken = default);
}
