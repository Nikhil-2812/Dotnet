using team_6_dotnet.Models.Roles;
using team_6_dotnet.Services.Roles;

namespace team_6_dotnet.Data;

/// <summary>
/// Development adapter for the existing Role &amp; Permission contracts.
/// </summary>
public sealed class InMemoryRolePersistence : IRolePersistence
{
    private readonly object _gate = new();
    private readonly List<Role> _roles = new();
    private readonly List<Permission> _permissions = new();
    private readonly List<RolePermission> _rolePermissions = new();
    private readonly List<UserRole> _userRoles = new();
    private int _nextRoleId = 1;
    private int _nextPermissionId = 1;
    private int _nextRolePermissionId = 1;
    private int _nextUserRoleId = 1;

    public InMemoryRolePersistence()
    {
        Seed();
    }

    public Task<Role?> GetRoleByIdAsync(int roleId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_roles.FirstOrDefault(role => role.Id == roleId));
        }
    }

    public Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Role>>(_roles.ToList());
        }
    }

    public Task<Role> CreateRoleAsync(Role role, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(role);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            role.Id = _nextRoleId++;
            _roles.Add(role);
            return Task.FromResult(role);
        }
    }

    public Task<Role> UpdateRoleAsync(Role role, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(role);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _roles.FindIndex(item => item.Id == role.Id);
            if (index >= 0)
            {
                _roles[index] = role;
            }

            return Task.FromResult(role);
        }
    }

    public Task<Permission?> GetPermissionByIdAsync(int permissionId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_permissions.FirstOrDefault(permission => permission.Id == permissionId));
        }
    }

    public Task<IReadOnlyList<Permission>> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Permission>>(_permissions.ToList());
        }
    }

    public Task<Permission> CreatePermissionAsync(Permission permission, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(permission);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            permission.Id = _nextPermissionId++;
            _permissions.Add(permission);
            return Task.FromResult(permission);
        }
    }

    public Task<Permission> UpdatePermissionAsync(Permission permission, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(permission);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _permissions.FindIndex(item => item.Id == permission.Id);
            if (index >= 0)
            {
                _permissions[index] = permission;
            }

            return Task.FromResult(permission);
        }
    }

    public Task<bool> RolePermissionExistsAsync(int roleId, int permissionId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_rolePermissions.Any(link => link.RoleId == roleId && link.PermissionId == permissionId));
        }
    }

    public Task<RolePermission> AddRolePermissionAsync(RolePermission rolePermission, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rolePermission);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            rolePermission.Id = _nextRolePermissionId++;
            _rolePermissions.Add(rolePermission);
            return Task.FromResult(rolePermission);
        }
    }

    public Task RemoveRolePermissionAsync(int roleId, int permissionId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _rolePermissions.RemoveAll(link => link.RoleId == roleId && link.PermissionId == permissionId);
            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<Permission>> GetPermissionsForRoleAsync(int roleId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var permissionIds = _rolePermissions
                .Where(link => link.RoleId == roleId)
                .Select(link => link.PermissionId)
                .ToHashSet();
            return Task.FromResult<IReadOnlyList<Permission>>(
                _permissions.Where(permission => permissionIds.Contains(permission.Id)).ToList());
        }
    }

    public Task<bool> UserRoleExistsAsync(int userId, int roleId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_userRoles.Any(link => link.UserId == userId && link.RoleId == roleId));
        }
    }

    public Task<UserRole> AddUserRoleAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userRole);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            userRole.Id = _nextUserRoleId++;
            _userRoles.Add(userRole);
            return Task.FromResult(userRole);
        }
    }

    public Task RemoveUserRoleAsync(int userId, int roleId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _userRoles.RemoveAll(link => link.UserId == userId && link.RoleId == roleId);
            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<Role>> GetRolesForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var roleIds = _userRoles.Where(link => link.UserId == userId).Select(link => link.RoleId).ToHashSet();
            return Task.FromResult<IReadOnlyList<Role>>(_roles.Where(role => roleIds.Contains(role.Id)).ToList());
        }
    }

    public Task<IReadOnlyList<int>> GetUsersForRoleAsync(int roleId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<int>>(
                _userRoles.Where(link => link.RoleId == roleId).Select(link => link.UserId).ToList());
        }
    }

    private void Seed()
    {
        AddRole(new Role { Name = "Administrator", Description = "Full system administration access.", IsSystemRole = true });
        AddRole(new Role { Name = "Inventory Manager", Description = "Manage inventory and asset operations." });
        AddPermission(new Permission { Module = "Inventory", Resource = "Asset", Action = "View", Code = "Inventory.Asset.View", Description = "View inventory assets.", IsActive = true });
        AddPermission(new Permission { Module = "Inventory", Resource = "Asset", Action = "Manage", Code = "Inventory.Asset.Manage", Description = "Create and update inventory assets.", IsActive = true });
        AddPermission(new Permission { Module = "Users", Resource = "User", Action = "Manage", Code = "Users.User.Manage", Description = "Manage user accounts.", IsActive = true });
        AddPermission(new Permission { Module = "Roles", Resource = "Role", Action = "Manage", Code = "Roles.Role.Manage", Description = "Manage roles and permissions.", IsActive = true });
        AddRolePermission(new RolePermission { RoleId = 1, PermissionId = 1 });
        AddRolePermission(new RolePermission { RoleId = 1, PermissionId = 2 });
        AddRolePermission(new RolePermission { RoleId = 1, PermissionId = 3 });
        AddRolePermission(new RolePermission { RoleId = 1, PermissionId = 4 });
        AddRolePermission(new RolePermission { RoleId = 2, PermissionId = 1 });
        AddRolePermission(new RolePermission { RoleId = 2, PermissionId = 2 });
    }

    private void AddRole(Role role)
    {
        role.Id = _nextRoleId++;
        role.IsActive = true;
        role.CreatedAt = DateTime.UtcNow;
        role.UpdatedAt = role.CreatedAt;
        _roles.Add(role);
    }

    private void AddPermission(Permission permission)
    {
        permission.Id = _nextPermissionId++;
        permission.CreatedAt = DateTime.UtcNow;
        _permissions.Add(permission);
    }

    private void AddRolePermission(RolePermission rolePermission)
    {
        rolePermission.Id = _nextRolePermissionId++;
        _rolePermissions.Add(rolePermission);
    }
}