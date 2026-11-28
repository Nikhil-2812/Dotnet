using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Api.DTOs;
using team_6_dotnet.Services.Authentication;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Roles;
using team_6_dotnet.Services.Users;

namespace team_6_dotnet.Controllers.Api;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;
    private readonly ITokenRevocationStore _tokenRevocationStore;
    private readonly IUserService _userService;
    private readonly IRoleService _roleService;
    private readonly IUserRoleService _userRoleService;
    public AuthController(
        IAuthenticationService authenticationService,
        ITokenRevocationStore tokenRevocationStore,
        IUserService userService,
        IRoleService roleService,
        IUserRoleService userRoleService)
    {
        ArgumentNullException.ThrowIfNull(authenticationService);
        ArgumentNullException.ThrowIfNull(tokenRevocationStore);
        ArgumentNullException.ThrowIfNull(userService);
        ArgumentNullException.ThrowIfNull(roleService);
        ArgumentNullException.ThrowIfNull(userRoleService);

        _authenticationService = authenticationService;
        _tokenRevocationStore = tokenRevocationStore;
        _userService = userService;
        _roleService = roleService;
        _userRoleService = userRoleService;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var defaultRole = (await _roleService.GetRolesAsync(cancellationToken).ConfigureAwait(false))
            .FirstOrDefault(role =>
                role.IsActive
                && string.Equals(
                    role.Name,
                    PublicRegistrationRoleNames.InventoryExecutive,
                    StringComparison.OrdinalIgnoreCase));
        if (defaultRole is null)
        {
            return Problem(
                detail: $"The active '{PublicRegistrationRoleNames.InventoryExecutive}' registration role is not configured.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        if (await _userService.EmailExistsAsync(request.Email, cancellationToken).ConfigureAwait(false)
            || await _userService.UsernameExistsAsync(request.Email, cancellationToken).ConfigureAwait(false))
        {
            return Conflict(new { message = "An account with that email already exists." });
        }

        int userId;
        try
        {
            userId = await _userService.CreateAsync(new UserWriteData
            {
                Username = request.Email,
                FullName = request.Name,
                Email = request.Email,
                Password = request.Password,
                IsActive = true
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException)
        {
            return Conflict(new { message = "An account with that email already exists." });
        }

        await _userRoleService.AssignRoleAsync(userId, defaultRole.Id, cancellationToken).ConfigureAwait(false);
        var user = await _userService.GetUserByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Problem("The new account could not be read after creation.");
        }

        return StatusCode(StatusCodes.Status201Created, new RegisterResponse
        {
            Id = user.Id,
            Name = user.FullName,
            Email = user.Email,
            CreatedAt = user.CreatedAt
        });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authenticationService
            .AuthenticateAsync(request.Email, request.Password, cancellationToken)
            .ConfigureAwait(false);
        if (!result.Succeeded || result.Token is null || result.UserId is null)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var user = await _userService.GetUserByIdAsync(result.UserId.Value, cancellationToken)
            .ConfigureAwait(false);
        if (user is null)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var token = new JwtSecurityTokenHandler().ReadJwtToken(result.Token);
        return Ok(new LoginResponse
        {
            Message = "Login successful.",
            Token = result.Token,
            ExpiresAt = token.ValidTo,
            UserId = user.Id,
            Name = user.FullName,
            Email = user.Email
        });
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me(CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        var user = await _userService.GetUserByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(new CurrentUserResponse
        {
            Id = user.Id,
            Name = user.FullName,
            Email = user.Email
        });
    }

    [Authorize]
    [HttpPost("logout")]
    [ProducesResponseType(typeof(LogoutResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!TryGetTokenMetadata(out var tokenId, out var expiresAt)
            || !TryGetUserId(out var userId))
        {
            return Unauthorized();
        }

        await _tokenRevocationStore
            .RevokeAsync(tokenId, userId, expiresAt, cancellationToken)
            .ConfigureAwait(false);
        return Ok(new LogoutResponse());
    }

    [Authorize]
    [HttpPost("change-password")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId) || !TryGetTokenMetadata(out var tokenId, out var expiresAt))
        {
            return Unauthorized();
        }

        if (string.Equals(request.CurrentPassword, request.NewPassword, StringComparison.Ordinal))
        {
            return BadRequest(new { message = "The new password must differ from the current password." });
        }

        var changed = await _userService.ChangePasswordAsync(
            userId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken).ConfigureAwait(false);
        if (!changed)
        {
            return BadRequest(new { message = "The current password is incorrect." });
        }

        await _tokenRevocationStore
            .RevokeAsync(tokenId, userId, expiresAt, cancellationToken)
            .ConfigureAwait(false);
        return Ok(new { message = "Password changed successfully." });
    }

    [Authorize(Policy = PermissionCodes.RoleManage)]
    [HttpPost("assign-role")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AssignRole(
        [FromBody] AssignRoleRequest request,
        CancellationToken cancellationToken)
    {
        if (await _userService.GetUserByIdAsync(request.TargetUserId, cancellationToken).ConfigureAwait(false) is null)
        {
            return NotFound(new { message = $"User with ID {request.TargetUserId} was not found." });
        }

        var role = (await _roleService.GetRolesAsync(cancellationToken).ConfigureAwait(false))
            .FirstOrDefault(candidate =>
                string.Equals(candidate.Name, request.RoleName, StringComparison.OrdinalIgnoreCase));
        if (role is null)
        {
            return NotFound(new { message = $"Role '{request.RoleName}' was not found." });
        }

        try
        {
            await _userRoleService.AssignRoleAsync(request.TargetUserId, role.Id, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return Ok(new { message = "Role assigned successfully." });
    }

    private bool TryGetUserId(out int userId)
    {
        return int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out userId) && userId > 0;
    }

    private bool TryGetTokenMetadata(out string tokenId, out DateTimeOffset expiresAt)
    {
        tokenId = User.FindFirst(JwtRegisteredClaimNames.Jti)?.Value ?? string.Empty;
        expiresAt = default;
        var expiration = User.FindFirst(JwtRegisteredClaimNames.Exp)?.Value;
        if (string.IsNullOrWhiteSpace(tokenId)
            || !long.TryParse(expiration, out var expirationUnixSeconds))
        {
            return false;
        }

        expiresAt = DateTimeOffset.FromUnixTimeSeconds(expirationUnixSeconds);
        return true;
    }
}
