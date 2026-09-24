namespace team_6_dotnet.Services.Authentication;

public sealed class AuthenticationResult
{
    public bool Succeeded { get; private init; }

    public string? Token { get; private init; }

    public string? ErrorMessage { get; private init; }

    public static AuthenticationResult Success(string token) =>
        new() { Succeeded = true, Token = token };

    public static AuthenticationResult InvalidCredentials() =>
        new() { ErrorMessage = "Invalid username/email or password." };

    public static AuthenticationResult InactiveAccount() =>
        new() { ErrorMessage = "Your account is inactive. Contact the administrator." };
}
