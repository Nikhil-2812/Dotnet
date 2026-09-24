namespace team_6_dotnet.Services.Authentication;

/// <summary>
/// User lookup port owned by Authentication and implemented by the Users module
/// against the shared ApplicationDbContext. Do not add a second User entity here.
/// Map Users fields: Id -> UserId, Username, Email, PasswordHash, IsActive.
/// </summary>
public interface IAuthenticationUserStore
{
    /// <summary>
    /// Finds a user by username or email (case-insensitive). Returns null when not found.
    /// Must not log or return the plaintext password.
    /// </summary>
    Task<AuthenticatedUserInfo?> FindByUsernameOrEmailAsync(
        string usernameOrEmail,
        CancellationToken cancellationToken = default);
}
