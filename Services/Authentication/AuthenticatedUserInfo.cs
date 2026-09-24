namespace team_6_dotnet.Services.Authentication;

/// <summary>
/// Authentication read-model for a Users-module user. This is not a User entity.
/// </summary>
public sealed class AuthenticatedUserInfo
{
    public int UserId { get; init; }

    public string Username { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string PasswordHash { get; init; } = string.Empty;

    public bool IsActive { get; init; }
}
