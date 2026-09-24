using team_6_dotnet.Models.Roles;

namespace team_6_dotnet.Services.Roles;

/// <summary>
/// Application contract for role queries and mutations.
/// Persistence is supplied by <see cref="IRolePersistence"/>. Permission assignment is not part of this contract.
/// </summary>
public interface IRoleService
{
    /// <summary>
    /// Returns all stored roles.
    /// </summary>
    Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single role by identifier, or null if it does not exist.
    /// </summary>
    Task<Role?> GetRoleByIdAsync(int roleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a role from write data. Callers cannot supply Id, CreatedAt, or UpdatedAt.
    /// </summary>
    Task<int> CreateAsync(RoleWriteData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates Name, Description, IsSystemRole, and IsActive. Preserves Id and CreatedAt.
    /// </summary>
    Task UpdateAsync(int roleId, RoleWriteData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets IsActive to true on an existing role.
    /// </summary>
    Task ActivateAsync(int roleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets IsActive to false on an existing role.
    /// </summary>
    Task DeactivateAsync(int roleId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Write payload for role create and update. Timestamps are assigned by the service.
/// </summary>
public sealed class RoleWriteData
{
    public string Name { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public bool IsSystemRole { get; init; }

    public bool IsActive { get; init; }
}
