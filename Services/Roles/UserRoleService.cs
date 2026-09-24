using team_6_dotnet.Models.Roles;

namespace team_6_dotnet.Services.Roles;

/// <summary>
/// Manages assignments between primitive user IDs and roles.
/// </summary>
public sealed class UserRoleService : IUserRoleService
{
    private readonly IRolePersistence _persistence;

    public UserRoleService(IRolePersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<IReadOnlyList<Role>> GetRolesForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        return await _persistence.GetRolesForUserAsync(userId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<int>> GetUsersForRoleAsync(
        int roleId,
        CancellationToken cancellationToken = default)
    {
        ValidateRoleId(roleId);
        return await _persistence.GetUsersForRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
    }

    public async Task AssignRoleAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(userId, roleId);

        var role = await _persistence.GetRoleByIdAsync(roleId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Role {roleId} was not found.");

        if (!role.IsActive)
        {
            throw new InvalidOperationException($"Role {roleId} is inactive.");
        }

        if (await _persistence.UserRoleExistsAsync(userId, roleId, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException($"Role {roleId} is already assigned to user {userId}.");
        }

        await _persistence.AddUserRoleAsync(
                new UserRole
                {
                    UserId = userId,
                    RoleId = roleId
                },
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task RevokeRoleAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(userId, roleId);

        if (!await _persistence.UserRoleExistsAsync(userId, roleId, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException($"Role {roleId} is not assigned to user {userId}.");
        }

        await _persistence.RemoveUserRoleAsync(userId, roleId, cancellationToken).ConfigureAwait(false);
    }

    public Task<bool> HasRoleAsync(
        int userId,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        ValidateIds(userId, roleId);
        return _persistence.UserRoleExistsAsync(userId, roleId, cancellationToken);
    }

    private static void ValidateIds(int userId, int roleId)
    {
        ValidateUserId(userId);
        ValidateRoleId(roleId);
    }

    private static void ValidateUserId(int userId)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("User ID must be positive.", nameof(userId));
        }
    }

    private static void ValidateRoleId(int roleId)
    {
        if (roleId <= 0)
        {
            throw new ArgumentException("Role ID must be positive.", nameof(roleId));
        }
    }
}
