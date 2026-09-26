using team_6_dotnet.Models.Roles;
using team_6_dotnet.Services.Authorization;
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
            if (_userRoles.Any(link => link.UserId == userRole.UserId && link.RoleId == userRole.RoleId))
            {
                throw new InvalidOperationException(
                    $"Role {userRole.RoleId} is already assigned to user {userRole.UserId}.");
            }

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
        var administrator = AddRole(new Role
        {
            Name = "Administrator",
            Description = "Full system administration access.",
            IsSystemRole = true
        });
        var inventoryManager = AddRole(new Role
        {
            Name = "Inventory Manager",
            Description = "Manage inventory and asset operations."
        });
        var assetManager = AddRole(new Role
        {
            Name = PublicRegistrationRoleNames.AssetManager,
            Description = "View and manage asset operations.",
            IsSystemRole = true
        });
        var inventoryExecutive = AddRole(new Role
        {
            Name = PublicRegistrationRoleNames.InventoryExecutive,
            Description = "View dashboards, assets, and categories.",
            IsSystemRole = true
        });

        var permissions = new Dictionary<string, Permission>(StringComparer.Ordinal)
        {
            [PermissionCodes.DashboardView] = AddPermission(new Permission
            {
                Module = "Dashboard",
                Resource = "Dashboard",
                Action = "View",
                Code = PermissionCodes.DashboardView,
                Description = "View dashboard analytics."
            }),
            [PermissionCodes.AssetView] = AddPermission(new Permission
            {
                Module = "Inventory",
                Resource = "Asset",
                Action = "View",
                Code = PermissionCodes.AssetView,
                Description = "View inventory assets."
            }),
            [PermissionCodes.AssetManage] = AddPermission(new Permission
            {
                Module = "Inventory",
                Resource = "Asset",
                Action = "Manage",
                Code = PermissionCodes.AssetManage,
                Description = "Create, update, assign, and manage asset lifecycle."
            }),
            [PermissionCodes.CategoryView] = AddPermission(new Permission
            {
                Module = "Inventory",
                Resource = "Category",
                Action = "View",
                Code = PermissionCodes.CategoryView,
                Description = "View asset categories."
            }),
            [PermissionCodes.CategoryManage] = AddPermission(new Permission
            {
                Module = "Inventory",
                Resource = "Category",
                Action = "Manage",
                Code = PermissionCodes.CategoryManage,
                Description = "Create and manage asset categories."
            }),
            [PermissionCodes.UserManage] = AddPermission(new Permission
            {
                Module = "Users",
                Resource = "User",
                Action = "Manage",
                Code = PermissionCodes.UserManage,
                Description = "Manage user accounts and role assignments."
            }),
            [PermissionCodes.RoleManage] = AddPermission(new Permission
            {
                Module = "Roles",
                Resource = "Role",
                Action = "Manage",
                Code = PermissionCodes.RoleManage,
                Description = "Manage roles and permissions."
            }),
            [PermissionCodes.OrganisationManage] = AddPermission(new Permission
            {
                Module = "Organisation",
                Resource = "Organisation",
                Action = "Manage",
                Code = PermissionCodes.OrganisationManage,
                Description = "Manage organisation records."
            }),
            [PermissionCodes.ReportView] = AddPermission(new Permission
            {
                Module = "Reports",
                Resource = "Report",
                Action = "View",
                Code = PermissionCodes.ReportView,
                Description = "View and export inventory reports."
            }),
            [PermissionCodes.AuditView] = AddPermission(new Permission
            {
                Module = "Audit",
                Resource = "Log",
                Action = "View",
                Code = PermissionCodes.AuditView,
                Description = "View the application audit trail."
            }),
            [PermissionCodes.MaintenanceView] = AddPermission(new Permission
            {
                Module = "Maintenance",
                Resource = "Record",
                Action = "View",
                Code = PermissionCodes.MaintenanceView,
                Description = "View maintenance records."
            }),
            [PermissionCodes.MaintenanceManage] = AddPermission(new Permission
            {
                Module = "Maintenance",
                Resource = "Record",
                Action = "Manage",
                Code = PermissionCodes.MaintenanceManage,
                Description = "Create and manage maintenance records."
            }),
            [PermissionCodes.TestEmail] = AddPermission(new Permission
            {
                Module = "Notifications",
                Resource = "Email",
                Action = "Test",
                Code = PermissionCodes.TestEmail,
                Description = "Use the local test email tools."
            })
        };

        foreach (var permission in permissions.Values)
        {
            AddRolePermission(new RolePermission
            {
                RoleId = administrator.Id,
                PermissionId = permission.Id
            });
        }

        AddRolePermission(new RolePermission
        {
            RoleId = inventoryManager.Id,
            PermissionId = permissions[PermissionCodes.DashboardView].Id
        });
        AddRolePermission(new RolePermission
        {
            RoleId = inventoryManager.Id,
            PermissionId = permissions[PermissionCodes.AssetView].Id
        });
        AddRolePermission(new RolePermission
        {
            RoleId = inventoryManager.Id,
            PermissionId = permissions[PermissionCodes.AssetManage].Id
        });
        AddRolePermission(new RolePermission
        {
            RoleId = assetManager.Id,
            PermissionId = permissions[PermissionCodes.DashboardView].Id
        });
        AddRolePermission(new RolePermission
        {
            RoleId = assetManager.Id,
            PermissionId = permissions[PermissionCodes.AssetView].Id
        });
        AddRolePermission(new RolePermission
        {
            RoleId = assetManager.Id,
            PermissionId = permissions[PermissionCodes.AssetManage].Id
        });
        AddRolePermission(new RolePermission
        {
            RoleId = inventoryExecutive.Id,
            PermissionId = permissions[PermissionCodes.DashboardView].Id
        });
        AddRolePermission(new RolePermission
        {
            RoleId = inventoryExecutive.Id,
            PermissionId = permissions[PermissionCodes.AssetView].Id
        });
        AddRolePermission(new RolePermission
        {
            RoleId = inventoryExecutive.Id,
            PermissionId = permissions[PermissionCodes.CategoryView].Id
        });

        AddUserRole(new UserRole { UserId = 1, RoleId = administrator.Id });
        AddUserRole(new UserRole { UserId = 2, RoleId = inventoryManager.Id });
    }

    private Role AddRole(Role role)
    {
        role.Id = _nextRoleId++;
        role.IsActive = true;
        role.CreatedAt = DateTime.UtcNow;
        role.UpdatedAt = role.CreatedAt;
        _roles.Add(role);
        return role;
    }

    private Permission AddPermission(Permission permission)
    {
        permission.Id = _nextPermissionId++;
        permission.IsActive = true;
        permission.CreatedAt = DateTime.UtcNow;
        _permissions.Add(permission);
        return permission;
    }

    private void AddRolePermission(RolePermission rolePermission)
    {
        rolePermission.Id = _nextRolePermissionId++;
        _rolePermissions.Add(rolePermission);
    }

    private void AddUserRole(UserRole userRole)
    {
        userRole.Id = _nextUserRoleId++;
        _userRoles.Add(userRole);
    }
}