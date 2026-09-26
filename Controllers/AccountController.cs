using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using team_6_dotnet.Models.Roles;
using team_6_dotnet.Services.Audit;
using team_6_dotnet.Services.Authentication;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Roles;
using team_6_dotnet.Services.Users;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

public sealed class AccountController : Controller
{
    private readonly IAuthenticationService _authenticationService;
    private readonly IUserService _userService;
    private readonly IRoleService _roleService;
    private readonly IRolePermissionService _rolePermissionService;
    private readonly IUserRoleService _userRoleService;
    private readonly IAuditService _auditService;
    private readonly JwtOptions _jwtOptions;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        IAuthenticationService authenticationService,
        IUserService userService,
        IRoleService roleService,
        IRolePermissionService rolePermissionService,
        IUserRoleService userRoleService,
        IAuditService auditService,
        IOptions<JwtOptions> jwtOptions,
        ILogger<AccountController> logger)
    {
        ArgumentNullException.ThrowIfNull(authenticationService);
        ArgumentNullException.ThrowIfNull(userService);
        ArgumentNullException.ThrowIfNull(roleService);
        ArgumentNullException.ThrowIfNull(rolePermissionService);
        ArgumentNullException.ThrowIfNull(userRoleService);
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(jwtOptions);
        ArgumentNullException.ThrowIfNull(logger);

        _authenticationService = authenticationService;
        _userService = userService;
        _roleService = roleService;
        _rolePermissionService = rolePermissionService;
        _userRoleService = userRoleService;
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

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Register(CancellationToken cancellationToken = default)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        var model = await PopulateRegistrationRolesAsync(new RegistrationViewModel(), cancellationToken)
            .ConfigureAwait(false);
        if (model.AvailableRoles.Count > 0)
        {
            model.RoleId = model.AvailableRoles[0].Id;
        }

        return View(model);
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegistrationViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Dashboard");
        }

        if (ModelState.IsValid)
        {
            if (await _userService.UsernameExistsAsync(model.Username, cancellationToken).ConfigureAwait(false))
            {
                ModelState.AddModelError(nameof(model.Username), "That username is already in use.");
            }

            if (await _userService.EmailExistsAsync(model.Email, cancellationToken).ConfigureAwait(false))
            {
                ModelState.AddModelError(nameof(model.Email), "That email address is already in use.");
            }
        }

        var roles = await GetSelfSelectableRolesAsync(cancellationToken).ConfigureAwait(false);
        var selectedRole = roles.FirstOrDefault(role => role.Id == model.RoleId);
        if (selectedRole is null)
        {
            ModelState.AddModelError(nameof(model.RoleId), "Choose an available role.");
        }

        if (!ModelState.IsValid)
        {
            model.AvailableRoles = ToRegistrationRoleOptions(roles);
            return View(model);
        }

        int userId;
        try
        {
            userId = await _userService.CreateAsync(new UserWriteData
            {
                Username = model.Username,
                FullName = model.FullName,
                Email = model.Email,
                Password = model.Password,
                IsActive = true
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            ModelState.AddModelError(string.Empty, "The account could not be created with those details. Review the username, email, and role.");
            model.AvailableRoles = ToRegistrationRoleOptions(
                await GetSelfSelectableRolesAsync(cancellationToken).ConfigureAwait(false));
            return View(model);
        }
        catch (ArgumentException)
        {
            ModelState.AddModelError(string.Empty, "The account details are invalid. Review the information and try again.");
            model.AvailableRoles = ToRegistrationRoleOptions(
                await GetSelfSelectableRolesAsync(cancellationToken).ConfigureAwait(false));
            return View(model);
        }

        await _userRoleService.AssignRoleAsync(userId, selectedRole!.Id, cancellationToken)
            .ConfigureAwait(false);

        await _auditService.RecordAsync(new AuditWriteData
        {
            ActorUserId = userId,
            Action = AuditActions.Register,
            EntityType = "User",
            EntityId = userId,
            Description = "Public account registration completed."
        }, cancellationToken).ConfigureAwait(false);

        TempData["SuccessMessage"] = "Registration successful. You can now sign in.";
        return RedirectToAction(nameof(Login));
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
                FullName = user.FullName,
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

    private async Task<RegistrationViewModel> PopulateRegistrationRolesAsync(
        RegistrationViewModel model,
        CancellationToken cancellationToken)
    {
        model.AvailableRoles = ToRegistrationRoleOptions(
            await GetSelfSelectableRolesAsync(cancellationToken).ConfigureAwait(false));
        return model;
    }

    private async Task<IReadOnlyList<Role>> GetSelfSelectableRolesAsync(CancellationToken cancellationToken)
    {
        var publicRolePermissionCodes = new HashSet<string>(StringComparer.Ordinal)
        {
            PermissionCodes.DashboardView,
            PermissionCodes.AssetView,
            PermissionCodes.AssetManage,
            PermissionCodes.CategoryView
        };

        var roles = await _roleService.GetRolesAsync(cancellationToken).ConfigureAwait(false);
        var availableRoles = new List<Role>();
        foreach (var role in roles.Where(role =>
                     role.IsActive && PublicRegistrationRoleNames.All.Contains(role.Name)))
        {
            var permissions = await _rolePermissionService
                .GetPermissionsForRoleAsync(role.Id, cancellationToken)
                .ConfigureAwait(false);
            var activeCodes = permissions
                .Where(permission => permission.IsActive)
                .Select(permission => permission.Code)
                .ToList();
            if (activeCodes.Count > 0 && activeCodes.All(publicRolePermissionCodes.Contains))
            {
                availableRoles.Add(role);
            }
        }

        return availableRoles.OrderBy(role => role.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static IList<RegistrationRoleOption> ToRegistrationRoleOptions(IEnumerable<Role> roles)
    {
        return roles.Select(role => new RegistrationRoleOption
        {
            Id = role.Id,
            Name = role.Name
        }).ToList();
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
