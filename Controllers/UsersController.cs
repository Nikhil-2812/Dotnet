using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Users;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize]
public sealed class UsersController : Controller
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        ArgumentNullException.ThrowIfNull(userService);
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? query,
        bool? activeOnly,
        CancellationToken cancellationToken = default)
    {
        var users = await _userService.SearchAsync(query, activeOnly, cancellationToken).ConfigureAwait(false);
        ViewData["Query"] = query;
        ViewData["ActiveOnly"] = activeOnly;
        return View(users.Select(ToListItem).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return user is null ? NotFound() : View(ToDetailsModel(user));
    }

    [HttpGet]
    public IActionResult Create() => View(new UserFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Password is required for a new user.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var id = await _userService.CreateAsync(ToWriteData(model), cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "User created successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return user is null ? NotFound() : View(ToFormModel(user));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        UserFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _userService.UpdateAsync(id, ToWriteData(model), cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "User updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken = default)
    {
        return await SetActiveAsync(id, true, cancellationToken).ConfigureAwait(false);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken = default)
    {
        return await SetActiveAsync(id, false, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IActionResult> SetActiveAsync(
        int id,
        bool isActive,
        CancellationToken cancellationToken)
    {
        try
        {
            if (isActive)
            {
                await _userService.ActivateAsync(id, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await _userService.DeactivateAsync(id, cancellationToken).ConfigureAwait(false);
            }

            TempData["SuccessMessage"] = isActive
                ? "User activated successfully."
                : "User deactivated successfully.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private static UserWriteData ToWriteData(UserFormViewModel model) => new()
    {
        Username = model.Username,
        Email = model.Email,
        Password = model.Password,
        IsActive = model.IsActive
    };

    private static UserFormViewModel ToFormModel(UserDetails user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        IsActive = user.IsActive
    };

    private static UserListItemViewModel ToListItem(UserSummary user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        IsActive = user.IsActive
    };

    private static UserDetailsViewModel ToDetailsModel(UserDetails user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Email = user.Email,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        UpdatedAt = user.UpdatedAt
    };
}
