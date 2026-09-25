using team_6_dotnet.Services.Roles;

namespace team_6_dotnet.Services.Authentication;

/// <summary>
/// Supplies active role names to the existing JWT authentication service.
/// </summary>
public sealed class UserRoleServiceAuthenticationRoleLookup : IAuthenticationRoleLookup
{
    private readonly IUserRoleService _userRoleService;

    public UserRoleServiceAuthenticationRoleLookup(IUserRoleService userRoleService)
    {
        ArgumentNullException.ThrowIfNull(userRoleService);
        _userRoleService = userRoleService;
    }

    public async Task<IReadOnlyList<string>> GetRoleNamesForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var roles = await _userRoleService.GetRolesForUserAsync(userId, cancellationToken).ConfigureAwait(false);
        return roles.Where(role => role.IsActive).Select(role => role.Name).ToList();
    }
}