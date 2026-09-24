using team_6_dotnet.Models.Roles;

namespace team_6_dotnet.Services.Roles;

/// <summary>
/// Permission queries and mutations. Persistence is supplied by <see cref="IRolePersistence"/>.
/// </summary>
public sealed class PermissionService : IPermissionService
{
    private readonly IRolePersistence _persistence;

    public PermissionService(IRolePersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public Task<IReadOnlyList<Permission>> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        return _persistence.GetPermissionsAsync(cancellationToken);
    }

    public Task<Permission?> GetPermissionByIdAsync(int permissionId, CancellationToken cancellationToken = default)
    {
        return _persistence.GetPermissionByIdAsync(permissionId, cancellationToken);
    }

    public async Task<int> CreateAsync(PermissionWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        var permission = new Permission
        {
            Module = NormalizeRequired(data.Module, nameof(PermissionWriteData.Module)),
            Resource = NormalizeRequired(data.Resource, nameof(PermissionWriteData.Resource)),
            Action = NormalizeRequired(data.Action, nameof(PermissionWriteData.Action)),
            Code = NormalizeRequired(data.Code, nameof(PermissionWriteData.Code)),
            Description = NormalizeDescription(data.Description),
            IsActive = data.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        var persisted = await _persistence.CreatePermissionAsync(permission, cancellationToken).ConfigureAwait(false);
        return persisted.Id;
    }

    public async Task UpdateAsync(int permissionId, PermissionWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        var permission = await RequirePermissionAsync(permissionId, cancellationToken).ConfigureAwait(false);
        permission.Module = NormalizeRequired(data.Module, nameof(PermissionWriteData.Module));
        permission.Resource = NormalizeRequired(data.Resource, nameof(PermissionWriteData.Resource));
        permission.Action = NormalizeRequired(data.Action, nameof(PermissionWriteData.Action));
        permission.Code = NormalizeRequired(data.Code, nameof(PermissionWriteData.Code));
        permission.Description = NormalizeDescription(data.Description);
        permission.IsActive = data.IsActive;

        await _persistence.UpdatePermissionAsync(permission, cancellationToken).ConfigureAwait(false);
    }

    public Task ActivateAsync(int permissionId, CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(permissionId, isActive: true, cancellationToken);
    }

    public Task DeactivateAsync(int permissionId, CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(permissionId, isActive: false, cancellationToken);
    }

    private async Task SetActiveAsync(int permissionId, bool isActive, CancellationToken cancellationToken)
    {
        var permission = await RequirePermissionAsync(permissionId, cancellationToken).ConfigureAwait(false);
        permission.IsActive = isActive;
        await _persistence.UpdatePermissionAsync(permission, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Permission> RequirePermissionAsync(int permissionId, CancellationToken cancellationToken)
    {
        return await _persistence.GetPermissionByIdAsync(permissionId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Permission {permissionId} was not found.");
    }

    private static string NormalizeRequired(string? value, string fieldName)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new ArgumentException($"{fieldName} is required.", fieldName);
        }

        return trimmed;
    }

    private static string NormalizeDescription(string? description)
    {
        return description?.Trim() ?? string.Empty;
    }
}
