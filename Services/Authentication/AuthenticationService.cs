using Microsoft.Extensions.Logging;

namespace team_6_dotnet.Services.Authentication;

public sealed class AuthenticationService : IAuthenticationService
{
    private readonly IAuthenticationUserStore _userStore;
    private readonly IAuthenticationRoleLookup _roleLookup;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<AuthenticationService> _logger;

    public AuthenticationService(
        IAuthenticationUserStore userStore,
        IAuthenticationRoleLookup roleLookup,
        IJwtTokenService jwtTokenService,
        ILogger<AuthenticationService> logger)
    {
        ArgumentNullException.ThrowIfNull(userStore);
        ArgumentNullException.ThrowIfNull(roleLookup);
        ArgumentNullException.ThrowIfNull(jwtTokenService);
        ArgumentNullException.ThrowIfNull(logger);

        _userStore = userStore;
        _roleLookup = roleLookup;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    public async Task<AuthenticationResult> AuthenticateAsync(
        string usernameOrEmail,
        string password,
        CancellationToken cancellationToken = default)
    {
        var identifier = usernameOrEmail?.Trim() ?? string.Empty;
        if (identifier.Length == 0 || string.IsNullOrEmpty(password))
        {
            return AuthenticationResult.InvalidCredentials();
        }

        var user = await _userStore
            .FindByUsernameOrEmailAsync(identifier, cancellationToken)
            .ConfigureAwait(false);

        if (user is null)
        {
            _logger.LogInformation("Login failed: no matching user for the supplied identifier.");
            return AuthenticationResult.InvalidCredentials();
        }

        if (!VerifyPassword(password, user.PasswordHash))
        {
            _logger.LogInformation("Login failed: invalid password for user {UserId}.", user.UserId);
            return AuthenticationResult.InvalidCredentials();
        }

        if (!user.IsActive)
        {
            _logger.LogInformation("Login rejected: inactive user {UserId}.", user.UserId);
            return AuthenticationResult.InactiveAccount();
        }

        var roleNames = await _roleLookup
            .GetRoleNamesForUserAsync(user.UserId, cancellationToken)
            .ConfigureAwait(false);

        var token = _jwtTokenService.CreateToken(user, roleNames);
        _logger.LogInformation("Login succeeded for user {UserId}.", user.UserId);
        return AuthenticationResult.Success(token);
    }

    private bool VerifyPassword(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(passwordHash))
        {
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, passwordHash);
        }
        catch (Exception)
        {
            _logger.LogWarning("Password verification failed because the stored hash is invalid.");
            return false;
        }
    }
}
