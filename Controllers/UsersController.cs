using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Audit;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Roles;
using team_6_dotnet.Services.Users;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize]
public sealed class UsersController : Controller
{
    private static readonly IReadOnlySet<string> AssetManagerAssignableRoles =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            PublicRegistrationRoleNames.AssetManager,
            "Inventory Manager"
        };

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

    [Authorize(Policy = PermissionCodes.UserRoleManage)]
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

    [Authorize(Policy = PermissionCodes.UserRoleManage)]
    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return user is null
            ? NotFound()
            : View(await BuildDetailsModelAsync(user, cancellationToken).ConfigureAwait(false));
    }

    [Authorize(Policy = PermissionCodes.UserRoleManage)]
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

        var role = (await _roleService.GetRolesAsync(cancellationToken).ConfigureAwait(false))
            .FirstOrDefault(candidate => candidate.Id == roleId);
        if (role is null)
        {
            return NotFound();
        }

        if (!await CanManageRoleAsync(role, cancellationToken).ConfigureAwait(false))
        {
            return Forbid();
        }

        try
        {
            var oppositeRoleName = GetOppositeManagedRoleName(role.Name);
            var assignedRoles = oppositeRoleName is null
                ? Array.Empty<team_6_dotnet.Models.Roles.Role>()
                : (await _userRoleService.GetRolesForUserAsync(id, cancellationToken).ConfigureAwait(false))
                    .Where(assignedRole => string.Equals(
                        assignedRole.Name,
                        oppositeRoleName,
                        StringComparison.OrdinalIgnoreCase))
                    .ToArray();

            if (GetCurrentUserId() == id
                && assignedRoles.Length > 0
                && string.Equals(role.Name, "Inventory Manager", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "You cannot remove your own last role with user-role management access.";
                return RedirectToAction(nameof(Details), new { id });
            }

            await _userRoleService.AssignRoleAsync(id, roleId, cancellationToken).ConfigureAwait(false);
            await RecordRoleChangeAsync(id, roleId, "assigned", cancellationToken).ConfigureAwait(false);
            foreach (var oppositeRole in assignedRoles)
            {
                await _userRoleService.RevokeRoleAsync(id, oppositeRole.Id, cancellationToken)
                    .ConfigureAwait(false);
                await RecordRoleChangeAsync(id, oppositeRole.Id, "revoked", cancellationToken)
                    .ConfigureAwait(false);
            }

            TempData["SuccessMessage"] = assignedRoles.Length > 0
                ? "Role changed successfully."
                : "Role assigned successfully.";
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

    [Authorize(Policy = PermissionCodes.UserRoleManage)]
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

        var role = (await _roleService.GetRolesAsync(cancellationToken).ConfigureAwait(false))
            .FirstOrDefault(candidate => candidate.Id == roleId);
        if (role is null)
        {
            return NotFound();
        }

        if (!await CanManageRoleAsync(role, cancellationToken).ConfigureAwait(false))
        {
            return Forbid();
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

    [Authorize(Policy = PermissionCodes.UserManage)]
    [HttpGet]
    public IActionResult Create() => View(new UserFormViewModel());

    [Authorize(Policy = PermissionCodes.UserManage)]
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

    [Authorize(Policy = PermissionCodes.UserManage)]
    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return user is null ? NotFound() : View(ToFormModel(user));
    }

    [Authorize(Policy = PermissionCodes.UserManage)]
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

    [Authorize(Policy = PermissionCodes.UserManage)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken = default)
    {
        return await SetActiveAsync(id, true, cancellationToken).ConfigureAwait(false);
    }

    [Authorize(Policy = PermissionCodes.UserManage)]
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
        var assignedRoles = await _userRoleService
            .GetRolesForUserAsync(user.Id, cancellationToken)
            .ConfigureAwait(false);
        var allRoles = await _roleService.GetRolesAsync(cancellationToken).ConfigureAwait(false);
        var canManageAllRoles = await CurrentUserCanManageAllRolesAsync(cancellationToken).ConfigureAwait(false);

        return new UserDetailsViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Username = user.Username,
            Email = user.Email,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt,
            CanManageAllRoles = canManageAllRoles,
            Roles = assignedRoles
                .OrderBy(role => role.Name)
                .Select(role => new UserRoleListItemViewModel { Id = role.Id, Name = role.Name })
                .ToList(),
            AvailableRoles = allRoles
                .Where(role => role.IsActive
                    && (canManageAllRoles || AssetManagerAssignableRoles.Contains(role.Name)))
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
                    && (string.Equals(permission.Code, PermissionCodes.UserManage, StringComparison.Ordinal)
                        || string.Equals(permission.Code, PermissionCodes.UserRoleManage, StringComparison.Ordinal))))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> CanManageRoleAsync(
        team_6_dotnet.Models.Roles.Role role,
        CancellationToken cancellationToken)
    {
        return await CurrentUserCanManageAllRolesAsync(cancellationToken).ConfigureAwait(false)
            || AssetManagerAssignableRoles.Contains(role.Name);
    }

    private static string? GetOppositeManagedRoleName(string roleName)
    {
        if (string.Equals(roleName, PublicRegistrationRoleNames.AssetManager, StringComparison.OrdinalIgnoreCase))
        {
            return "Inventory Manager";
        }

        if (string.Equals(roleName, "Inventory Manager", StringComparison.OrdinalIgnoreCase))
        {
            return PublicRegistrationRoleNames.AssetManager;
        }

        return null;
    }

    private async Task<bool> CurrentUserCanManageAllRolesAsync(CancellationToken cancellationToken)
    {
        var currentUserRoles = await _userRoleService
            .GetRolesForUserAsync(GetCurrentUserId(), cancellationToken)
            .ConfigureAwait(false);
        foreach (var role in currentUserRoles.Where(role => role.IsActive))
        {
            var permissions = await _rolePermissionService
                .GetPermissionsForRoleAsync(role.Id, cancellationToken)
                .ConfigureAwait(false);
            if (permissions.Any(permission =>
                    permission.IsActive
                    && string.Equals(permission.Code, PermissionCodes.RoleManage, StringComparison.Ordinal)))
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
