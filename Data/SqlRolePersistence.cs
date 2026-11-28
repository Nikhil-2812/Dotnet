using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Models.Roles;
using team_6_dotnet.Services.Roles;

namespace team_6_dotnet.Data;

public sealed class SqlRolePersistence : IRolePersistence
{
    private readonly ApplicationDbContext _dbContext;

    public SqlRolePersistence(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public Task<Role?> GetRoleByIdAsync(int roleId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Roles.AsNoTracking()
            .FirstOrDefaultAsync(role => role.Id == roleId, cancellationToken);
    }

    public async Task<IReadOnlyList<Role>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Roles.AsNoTracking()
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Role> CreateRoleAsync(Role role, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(role);
        _dbContext.Roles.Add(role);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return role;
    }

    public async Task<Role> UpdateRoleAsync(Role role, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(role);
        _dbContext.Roles.Update(role);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return role;
    }

    public Task<Permission?> GetPermissionByIdAsync(int permissionId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Permissions.AsNoTracking()
            .FirstOrDefaultAsync(permission => permission.Id == permissionId, cancellationToken);
    }

    public async Task<IReadOnlyList<Permission>> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Permissions.AsNoTracking()
            .OrderBy(permission => permission.Module)
            .ThenBy(permission => permission.Resource)
            .ThenBy(permission => permission.Action)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Permission> CreatePermissionAsync(
        Permission permission,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(permission);
        _dbContext.Permissions.Add(permission);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return permission;
    }

    public async Task<Permission> UpdatePermissionAsync(
        Permission permission,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(permission);
        _dbContext.Permissions.Update(permission);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return permission;
    }

    public Task<bool> RolePermissionExistsAsync(
        int roleId,
        int permissionId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.RolePermissions.AnyAsync(
            link => link.RoleId == roleId && link.PermissionId == permissionId,
            cancellationToken);
    }

    public async Task<RolePermission> AddRolePermissionAsync(
        RolePermission rolePermission,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(rolePermission);
        _dbContext.RolePermissions.Add(rolePermission);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return rolePermission;
    }

    public async Task RemoveRolePermissionAsync(
        int roleId,
        int permissionId,
        CancellationToken cancellationToken = default)
    {
        var link = await _dbContext.RolePermissions.FirstOrDefaultAsync(
            candidate => candidate.RoleId == roleId && candidate.PermissionId == permissionId,
            cancellationToken).ConfigureAwait(false);
        if (link is null)
        {
            return;
        }

        _dbContext.RolePermissions.Remove(link);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Permission>> GetPermissionsForRoleAsync(
        int roleId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.RolePermissions.AsNoTracking()
            .Where(link => link.RoleId == roleId)
            .Join(
                _dbContext.Permissions.AsNoTracking(),
                link => link.PermissionId,
                permission => permission.Id,
                (_, permission) => permission)
            .OrderBy(permission => permission.Module)
            .ThenBy(permission => permission.Resource)
            .ThenBy(permission => permission.Action)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<bool> UserRoleExistsAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.UserRoles.AnyAsync(
            link => link.UserId == userId && link.RoleId == roleId,
            cancellationToken);
    }

    public async Task<UserRole> AddUserRoleAsync(
        UserRole userRole,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userRole);
        _dbContext.UserRoles.Add(userRole);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return userRole;
    }

    public async Task RemoveUserRoleAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        var link = await _dbContext.UserRoles.FirstOrDefaultAsync(
            candidate => candidate.UserId == userId && candidate.RoleId == roleId,
            cancellationToken).ConfigureAwait(false);
        if (link is null)
        {
            return;
        }

        _dbContext.UserRoles.Remove(link);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Role>> GetRolesForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserRoles.AsNoTracking()
            .Where(link => link.UserId == userId)
            .Join(
                _dbContext.Roles.AsNoTracking(),
                link => link.RoleId,
                role => role.Id,
                (_, role) => role)
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<int>> GetUsersForRoleAsync(
        int roleId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.UserRoles.AsNoTracking()
            .Where(link => link.RoleId == roleId)
            .Select(link => link.UserId)
            .OrderBy(userId => userId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
