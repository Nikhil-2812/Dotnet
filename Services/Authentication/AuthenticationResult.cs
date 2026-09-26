namespace team_6_dotnet.Services.Authentication;

public sealed class AuthenticationResult
{
    public bool Succeeded { get; private init; }

    public string? Token { get; private init; }

    public string? ErrorMessage { get; private init; }

    public int? UserId { get; private init; }

    public string? FailureReason { get; private init; }

    public static AuthenticationResult Success(string token, int userId) =>
        new() { Succeeded = true, Token = token, UserId = userId };

    public static AuthenticationResult InvalidCredentials(int? userId = null) =>
        new()
        {
            UserId = userId,
            ErrorMessage = "Invalid username/email or password.",
            FailureReason = "InvalidCredentials"
        };

    public static AuthenticationResult InactiveAccount(int userId) =>
        new()
        {
            UserId = userId,
            ErrorMessage = "Your account is inactive. Contact the administrator.",
            FailureReason = "InactiveAccount"
        };
}
