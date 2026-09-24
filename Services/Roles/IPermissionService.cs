using team_6_dotnet.Models.Roles;

namespace team_6_dotnet.Services.Roles;

/// <summary>
/// Application contract for permission queries and mutations.
/// Persistence is supplied by <see cref="IRolePersistence"/>. Role assignment is not part of this contract.
/// </summary>
public interface IPermissionService
{
    /// <summary>
    /// Returns all stored permissions.
    /// </summary>
    Task<IReadOnlyList<Permission>> GetPermissionsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single permission by identifier, or null if it does not exist.
    /// </summary>
    Task<Permission?> GetPermissionByIdAsync(int permissionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a permission from write data. Callers cannot supply Id or CreatedAt.
    /// </summary>
    Task<int> CreateAsync(PermissionWriteData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates Module, Resource, Action, Code, Description, and IsActive. Preserves Id and CreatedAt.
    /// </summary>
    Task UpdateAsync(int permissionId, PermissionWriteData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets IsActive to true on an existing permission.
    /// </summary>
    Task ActivateAsync(int permissionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets IsActive to false on an existing permission.
    /// </summary>
    Task DeactivateAsync(int permissionId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Write payload for permission create and update. Id and CreatedAt are assigned by the service.
/// </summary>
public sealed class PermissionWriteData
{
    public string Module { get; init; } = string.Empty;

    public string Resource { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public bool IsActive { get; init; }
}
