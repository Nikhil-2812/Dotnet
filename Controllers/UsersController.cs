using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Audit;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Roles;
using team_6_dotnet.Services.Users;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize(Policy = PermissionCodes.UserManage)]
public sealed class UsersController : Controller
{
    private readonly IUserService _userService;
    private readonly IRoleService _roleService;
    private readonly IUserRoleService _userRoleService;
    private readonly IRolePermissionService _rolePermissionService;
    private readonly IAuditService _auditService;

    public UsersController(
        IUserService userService,
        IRoleService roleService,
        IUserRoleService userRoleService,
        IRolePermissionService rolePermissionService,
        IAuditService auditService)
    {
        ArgumentNullException.ThrowIfNull(userService);
        ArgumentNullException.ThrowIfNull(roleService);
        ArgumentNullException.ThrowIfNull(userRoleService);
        ArgumentNullException.ThrowIfNull(rolePermissionService);
        ArgumentNullException.ThrowIfNull(auditService);
        _userService = userService;
        _roleService = roleService;
        _userRoleService = userRoleService;
        _rolePermissionService = rolePermissionService;
        _auditService = auditService;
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
        return user is null
            ? NotFound()
            : View(await BuildDetailsModelAsync(user, cancellationToken).ConfigureAwait(false));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(
        int id,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        try
        {
            await _userRoleService.AssignRoleAsync(id, roleId, cancellationToken).ConfigureAwait(false);
            await RecordRoleChangeAsync(id, roleId, "assigned", cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Role assigned successfully.";
        }
        catch (ArgumentException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeRole(
        int id,
        int roleId,
        CancellationToken cancellationToken = default)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound();
        }

        try
        {
            if (GetCurrentUserId() == id
                && !await RetainsUserManagementPermissionAsync(id, roleId, cancellationToken).ConfigureAwait(false))
            {
                TempData["ErrorMessage"] = "You cannot remove your own last role with user-management access.";
                return RedirectToAction(nameof(Details), new { id });
            }

            await _userRoleService.RevokeRoleAsync(id, roleId, cancellationToken).ConfigureAwait(false);
            await RecordRoleChangeAsync(id, roleId, "revoked", cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Role revoked successfully.";
        }
        catch (ArgumentException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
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
            await RecordUserEventAsync(
                id,
                AuditActions.Create,
                "User account created.",
                cancellationToken).ConfigureAwait(false);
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
            await RecordUserEventAsync(
                id,
                AuditActions.Update,
                "User account details updated.",
                cancellationToken).ConfigureAwait(false);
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

            await RecordUserEventAsync(
                id,
                AuditActions.StatusChange,
                isActive ? "User account activated." : "User account deactivated.",
                cancellationToken).ConfigureAwait(false);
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
        FullName = model.FullName,
        Email = model.Email,
        Password = model.Password,
        IsActive = model.IsActive
    };

    private static UserFormViewModel ToFormModel(UserDetails user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Username = user.Username,
        Email = user.Email,
        IsActive = user.IsActive
    };

    private static UserListItemViewModel ToListItem(UserSummary user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        FullName = user.FullName,
        Email = user.Email,
        IsActive = user.IsActive
    };

    private async Task<UserDetailsViewModel> BuildDetailsModelAsync(
        UserDetails user,
        CancellationToken cancellationToken)
    {
        var assignedRolesTask = _userRoleService.GetRolesForUserAsync(user.Id, cancellationToken);
        var allRolesTask = _roleService.GetRolesAsync(cancellationToken);
        await Task.WhenAll(assignedRolesTask, allRolesTask).ConfigureAwait(false);

        return new UserDetailsViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Email = user.Email,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            Roles = assignedRolesTask.Result
                .OrderBy(role => role.Name)
                .Select(role => new UserRoleListItemViewModel { Id = role.Id, Name = role.Name })
                .ToList(),
            AvailableRoles = allRolesTask.Result
                .Where(role => role.IsActive)
                .OrderBy(role => role.Name)
                .Select(role => new UserRoleOptionViewModel { Id = role.Id, Name = role.Name })
                .ToList()
        };
    }

    private async Task<bool> RetainsUserManagementPermissionAsync(
        int userId,
        int roleIdToRevoke,
        CancellationToken cancellationToken)
    {
        var roles = await _userRoleService.GetRolesForUserAsync(userId, cancellationToken).ConfigureAwait(false);
        foreach (var role in roles.Where(role => role.Id != roleIdToRevoke && role.IsActive))
        {
            var permissions = await _rolePermissionService
                .GetPermissionsForRoleAsync(role.Id, cancellationToken)
                .ConfigureAwait(false);
            if (permissions.Any(permission =>
                    permission.IsActive
                    && string.Equals(permission.Code, PermissionCodes.UserManage, StringComparison.Ordinal)))
            {
                return true;
            }
        }

        return false;
    }

    private async Task RecordRoleChangeAsync(
        int userId,
        int roleId,
        string change,
        CancellationToken cancellationToken)
    {
        await _auditService.RecordAsync(new AuditWriteData
        {
            ActorUserId = GetCurrentUserId(),
            Action = AuditActions.RoleChange,
            EntityType = "UserRole",
            EntityId = userId,
            Description = $"Role {roleId} {change} for user {userId}."
        }, cancellationToken).ConfigureAwait(false);
    }

    private Task RecordUserEventAsync(
        int userId,
        string action,
        string description,
        CancellationToken cancellationToken)
    {
        return _auditService.RecordAsync(new AuditWriteData
        {
            ActorUserId = GetCurrentUserId(),
            Action = action,
            EntityType = "User",
            EntityId = userId,
            Description = description
        }, cancellationToken);
    }

    private int GetCurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) && userId > 0
            ? userId
            : throw new InvalidOperationException("Your authenticated user ID is unavailable.");
    }
}
