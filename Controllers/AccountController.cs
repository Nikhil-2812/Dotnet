using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using team_6_dotnet.Services.Audit;
using team_6_dotnet.Services.Authentication;
using team_6_dotnet.Services.Users;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

public sealed class AccountController : Controller
{
    private readonly IAuthenticationService _authenticationService;
    private readonly IUserService _userService;
    private readonly IAuditService _auditService;
    private readonly JwtOptions _jwtOptions;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        IAuthenticationService authenticationService,
        IUserService userService,
        IAuditService auditService,
        IOptions<JwtOptions> jwtOptions,
        ILogger<AccountController> logger)
    {
        ArgumentNullException.ThrowIfNull(authenticationService);
        ArgumentNullException.ThrowIfNull(userService);
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(jwtOptions);
        ArgumentNullException.ThrowIfNull(logger);

        _authenticationService = authenticationService;
        _userService = userService;
        _auditService = auditService;
        _jwtOptions = jwtOptions.Value;
        _logger = logger;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null, CancellationToken cancellationToken = default)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            await RecordLoginAuditAsync(null, false, "InvalidRequest", cancellationToken).ConfigureAwait(false);
            return View(model);
        }

        AuthenticationResult result;
        try
        {
            result = await _authenticationService
                .AuthenticateAsync(model.UsernameOrEmail, model.Password, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Login failed due to an unexpected error.");
            await RecordLoginAuditAsync(null, false, "AuthenticationError", cancellationToken).ConfigureAwait(false);
            ModelState.AddModelError(string.Empty, "Invalid username/email or password.");
            model.Password = string.Empty;
            return View(model);
        }

        if (!result.Succeeded)
        {
            await RecordLoginAuditAsync(
                result.UserId,
                false,
                result.FailureReason ?? "AuthenticationRejected",
                cancellationToken).ConfigureAwait(false);
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Invalid username/email or password.");
            model.Password = string.Empty;
            return View(model);
        }

        await RecordLoginAuditAsync(result.UserId, true, null, cancellationToken).ConfigureAwait(false);
        var lifetime = TimeSpan.FromMinutes(_jwtOptions.ExpiryMinutes);
        var cookieOptions = model.RememberMe
            ? AccessTokenCookie.CreatePersistent(lifetime)
            : AccessTokenCookie.Create();

        Response.Cookies.Append(AccessTokenCookie.Name, result.Token!, cookieOptions);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile(CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Forbid();
        }

        var user = await _userService.GetUserByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        return user is null
            ? NotFound()
            : View(new AccountProfileViewModel
            {
                Username = user.Username,
                Email = user.Email,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            });
    }

    [HttpGet]
    [Authorize]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!TryGetCurrentUserId(out var userId))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            await RecordPasswordChangeAuditAsync(
                userId,
                false,
                "ValidationFailed",
                cancellationToken).ConfigureAwait(false);
            return View(model);
        }

        var changed = await _userService.ChangePasswordAsync(
            userId,
            model.CurrentPassword,
            model.NewPassword,
            cancellationToken).ConfigureAwait(false);

        if (!changed)
        {
            await RecordPasswordChangeAuditAsync(
                userId,
                false,
                "CurrentPasswordRejected",
                cancellationToken).ConfigureAwait(false);
            ModelState.AddModelError(nameof(model.CurrentPassword), "The current password is incorrect.");
            model.CurrentPassword = string.Empty;
            model.NewPassword = string.Empty;
            model.ConfirmNewPassword = string.Empty;
            return View(model);
        }

        await RecordPasswordChangeAuditAsync(userId, true, null, cancellationToken).ConfigureAwait(false);
        TempData["SuccessMessage"] = "Your password was changed successfully.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken = default)
    {
        Response.Cookies.Delete(AccessTokenCookie.Name, AccessTokenCookie.CreateDeletion());
        var userId = TryGetCurrentUserId(out var authenticatedUserId) ? authenticatedUserId : (int?)null;
        await _auditService.RecordAsync(new AuditWriteData
        {
            ActorUserId = userId,
            Action = AuditActions.Logout,
            EntityType = userId is null ? null : "User",
            EntityId = userId,
            Description = "Logout completed."
        }, cancellationToken).ConfigureAwait(false);
        return RedirectToAction(nameof(Login));
    }

    private async Task RecordLoginAuditAsync(
        int? userId,
        bool succeeded,
        string? failureReason,
        CancellationToken cancellationToken)
    {
        await _auditService.RecordAsync(new AuditWriteData
        {
            ActorUserId = userId,
            Action = AuditActions.Login,
            EntityType = userId is null ? null : "User",
            EntityId = userId,
            Description = succeeded ? "Login completed." : "Login rejected.",
            Succeeded = succeeded,
            FailureReason = failureReason
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task RecordPasswordChangeAuditAsync(
        int userId,
        bool succeeded,
        string? failureReason,
        CancellationToken cancellationToken)
    {
        await _auditService.RecordAsync(new AuditWriteData
        {
            ActorUserId = userId,
            Action = AuditActions.PasswordChange,
            EntityType = "User",
            EntityId = userId,
            Description = succeeded
                ? "Self-service password change completed."
                : "Self-service password change rejected.",
            Succeeded = succeeded,
            FailureReason = failureReason
        }, cancellationToken).ConfigureAwait(false);
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId) && userId > 0;
    }
}
