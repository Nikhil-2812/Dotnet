using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using team_6_dotnet.Services.Authentication;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

public sealed class AccountController : Controller
{
    private readonly IAuthenticationService _authenticationService;
    private readonly JwtOptions _jwtOptions;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        IAuthenticationService authenticationService,
        IOptions<JwtOptions> jwtOptions,
        ILogger<AccountController> logger)
    {
        ArgumentNullException.ThrowIfNull(authenticationService);
        ArgumentNullException.ThrowIfNull(jwtOptions);
        ArgumentNullException.ThrowIfNull(logger);

        _authenticationService = authenticationService;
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
            ModelState.AddModelError(string.Empty, "Invalid username/email or password.");
            model.Password = string.Empty;
            return View(model);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Invalid username/email or password.");
            model.Password = string.Empty;
            return View(model);
        }

        var lifetime = TimeSpan.FromMinutes(_jwtOptions.ExpiryMinutes);
        var cookieOptions = model.RememberMe
            ? AccessTokenCookie.CreatePersistent(lifetime)
            : AccessTokenCookie.Create(lifetime);

        Response.Cookies.Append(AccessTokenCookie.Name, result.Token!, cookieOptions);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(AccessTokenCookie.Name, AccessTokenCookie.CreateDeletion());
        return RedirectToAction(nameof(Login));
    }
}
