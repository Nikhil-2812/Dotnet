using team_6_dotnet.Models.Roles;

namespace team_6_dotnet.Services.Roles;

public sealed class RolePermissionService : IRolePermissionService
{
    private readonly IRolePersistence _persistence;

    public RolePermissionService(IRolePersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<IReadOnlyList<Permission>> GetPermissionsForRoleAsync(
        int roleId,
        CancellationToken cancellationToken = default)
    {
        _ = await RequireRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
        return await _persistence.GetPermissionsForRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
    }

    public async Task SetPermissionsAsync(
        int roleId,
        IReadOnlyCollection<int> permissionIds,
        CancellationToken cancellationToken = default)
    {
        var role = await RequireRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
        if (role.IsSystemRole)
        {
            throw new InvalidOperationException("System role permissions cannot be changed.");
        }

        var requestedIds = permissionIds?.Distinct().ToHashSet() ?? new HashSet<int>();
        var allPermissions = await _persistence.GetPermissionsAsync(cancellationToken).ConfigureAwait(false);
        var selectedPermissions = allPermissions.Where(permission => requestedIds.Contains(permission.Id)).ToList();
        if (selectedPermissions.Count != requestedIds.Count)
        {
            throw new ArgumentException("One or more selected permissions are invalid.", nameof(permissionIds));
        }

        if (selectedPermissions.Any(permission => !permission.IsActive))
        {
            throw new InvalidOperationException("Inactive permissions cannot be assigned to a role.");
        }

        var currentPermissions = await _persistence.GetPermissionsForRoleAsync(roleId, cancellationToken)
            .ConfigureAwait(false);
        var currentIds = currentPermissions.Select(permission => permission.Id).ToHashSet();

        foreach (var permissionId in currentIds.Except(requestedIds))
        {
            await _persistence.RemoveRolePermissionAsync(roleId, permissionId, cancellationToken).ConfigureAwait(false);
        }

        foreach (var permissionId in requestedIds.Except(currentIds))
        {
            await _persistence.AddRolePermissionAsync(
                new RolePermission { RoleId = roleId, PermissionId = permissionId },
                cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<Role> RequireRoleAsync(int roleId, CancellationToken cancellationToken)
    {
        return await _persistence.GetRoleByIdAsync(roleId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Role {roleId} was not found.");
    }
}