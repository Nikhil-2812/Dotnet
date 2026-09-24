namespace team_6_dotnet.Services.Authentication;

/// <summary>
/// Registered until the Users module supplies an ApplicationDbContext-backed
/// <see cref="IAuthenticationUserStore"/>. Login then returns invalid credentials.
/// </summary>
public sealed class UnavailableAuthenticationUserStore : IAuthenticationUserStore
{
    public Task<AuthenticatedUserInfo?> FindByUsernameOrEmailAsync(
        string usernameOrEmail,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult<AuthenticatedUserInfo?>(null);
    }
}
