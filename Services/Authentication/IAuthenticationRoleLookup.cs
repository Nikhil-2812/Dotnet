namespace team_6_dotnet.Services.Authentication;

/// <summary>
/// Supplies role names for JWT claims.
/// After the Roles branch is merged, replace <see cref="EmptyAuthenticationRoleLookup"/>
/// with an adapter that calls IUserRoleService.GetRolesForUserAsync and returns active role names.
/// </summary>
public interface IAuthenticationRoleLookup
{
    Task<IReadOnlyList<string>> GetRoleNamesForUserAsync(
        int userId,
        CancellationToken cancellationToken = default);
}
