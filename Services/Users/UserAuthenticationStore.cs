using team_6_dotnet.Services.Authentication;

namespace team_6_dotnet.Services.Users;

/// <summary>
/// Adapts the Users module's persistence to the existing authentication lookup contract.
/// </summary>
public sealed class UserAuthenticationStore : IAuthenticationUserStore
{
    private readonly IUserPersistence _persistence;

    public UserAuthenticationStore(IUserPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<AuthenticatedUserInfo?> FindByUsernameOrEmailAsync(
        string usernameOrEmail,
        CancellationToken cancellationToken = default)
    {
        var identifier = usernameOrEmail?.Trim() ?? string.Empty;
        if (identifier.Length == 0)
        {
            return null;
        }

        var user = await _persistence.GetUserByUsernameAsync(identifier, cancellationToken).ConfigureAwait(false)
            ?? await _persistence.GetUserByEmailAsync(identifier, cancellationToken).ConfigureAwait(false);

        return user is null
            ? null
            : new AuthenticatedUserInfo
            {
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                PasswordHash = user.PasswordHash,
                IsActive = user.IsActive
            };
    }
}