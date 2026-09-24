namespace team_6_dotnet.Services.Authentication;

/// <summary>
/// Placeholder used until Roles is merged and
/// <see cref="UserRoleServiceAuthenticationRoleLookup"/> is registered.
/// </summary>
public sealed class EmptyAuthenticationRoleLookup : IAuthenticationRoleLookup
{
    public Task<IReadOnlyList<string>> GetRoleNamesForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
    }
}
