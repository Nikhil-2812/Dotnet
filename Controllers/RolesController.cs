using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Models.Roles;
using team_6_dotnet.Services.Audit;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Roles;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize(Policy = PermissionCodes.RoleManage)]
public sealed class RolesController : Controller
{
    private readonly IRoleService _roleService;
    private readonly IPermissionService _permissionService;
    private readonly IRolePermissionService _rolePermissionService;
    private readonly IAuditService _auditService;

    public RolesController(
        IRoleService roleService,
        IPermissionService permissionService,
        IRolePermissionService rolePermissionService,
        IAuditService auditService)
    {
        ArgumentNullException.ThrowIfNull(roleService);
        ArgumentNullException.ThrowIfNull(permissionService);
        ArgumentNullException.ThrowIfNull(rolePermissionService);
        ArgumentNullException.ThrowIfNull(auditService);
        _roleService = roleService;
        _permissionService = permissionService;
        _rolePermissionService = rolePermissionService;
        _auditService = auditService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var roles = await _roleService.GetRolesAsync(cancellationToken).ConfigureAwait(false);
        var models = new List<RoleListItemViewModel>(roles.Count);
        foreach (var role in roles.OrderBy(item => item.Name))
        {
            var permissions = await _rolePermissionService.GetPermissionsForRoleAsync(role.Id, cancellationToken)
                .ConfigureAwait(false);
            models.Add(ToListItem(role, permissions.Count));
        }

        return View(models);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var model = await BuildDetailsAsync(id, cancellationToken).ConfigureAwait(false);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new RoleFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var id = await _roleService.CreateAsync(ToWriteData(model), cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Role created successfully.";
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
        var role = await _roleService.GetRoleByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return role is null ? NotFound() : View(ToFormModel(role));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        RoleFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _roleService.UpdateAsync(id, ToWriteData(model), cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Role updated successfully.";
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
    public async Task<IActionResult> Permissions(int id, CancellationToken cancellationToken = default)
    {
        var model = await BuildPermissionModelAsync(id, cancellationToken).ConfigureAwait(false);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Permissions(
        int id,
        RolePermissionViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.RoleId = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var selectedIds = model.Permissions.Where(permission => permission.Selected).Select(permission => permission.Id).ToArray();
            await _rolePermissionService.SetPermissionsAsync(id, selectedIds, cancellationToken).ConfigureAwait(false);
            await _auditService.RecordAsync(new AuditWriteData
            {
                ActorUserId = GetCurrentUserId(),
                Action = AuditActions.PermissionChange,
                EntityType = "Role",
                EntityId = id,
                Description = $"Permissions updated for role {id}."
            }, cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Role permissions updated successfully.";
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

    private async Task<IActionResult> SetActiveAsync(int id, bool active, CancellationToken cancellationToken)
    {
        try
        {
            if (active)
            {
                await _roleService.ActivateAsync(id, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await _roleService.DeactivateAsync(id, cancellationToken).ConfigureAwait(false);
            }

            TempData["SuccessMessage"] = active ? "Role activated successfully." : "Role deactivated successfully.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<RoleDetailsViewModel?> BuildDetailsAsync(int id, CancellationToken cancellationToken)
    {
        var role = await _roleService.GetRoleByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (role is null)
        {
            return null;
        }

        var permissions = await _rolePermissionService.GetPermissionsForRoleAsync(id, cancellationToken).ConfigureAwait(false);
        return new RoleDetailsViewModel
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            IsSystemRole = role.IsSystemRole,
            IsActive = role.IsActive,
            CreatedAt = role.CreatedAt,
            UpdatedAt = role.UpdatedAt,
            Permissions = permissions.Select(ToPermissionListItem).ToList()
        };
    }

    private async Task<RolePermissionViewModel?> BuildPermissionModelAsync(int id, CancellationToken cancellationToken)
    {
        var role = await _roleService.GetRoleByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (role is null)
        {
            return null;
        }

        var allPermissions = await _permissionService.GetPermissionsAsync(cancellationToken).ConfigureAwait(false);
        var assigned = await _rolePermissionService.GetPermissionsForRoleAsync(id, cancellationToken).ConfigureAwait(false);
        var assignedIds = assigned.Select(permission => permission.Id).ToHashSet();

        return new RolePermissionViewModel
        {
            RoleId = role.Id,
            RoleName = role.Name,
            IsSystemRole = role.IsSystemRole,
            Permissions = allPermissions
                .Where(permission => permission.IsActive || assignedIds.Contains(permission.Id))
                .OrderBy(permission => permission.Module)
                .ThenBy(permission => permission.Resource)
                .ThenBy(permission => permission.Action)
                .Select(permission => new PermissionSelectionViewModel
                {
                    Id = permission.Id,
                    Module = permission.Module,
                    Resource = permission.Resource,
                    Action = permission.Action,
                    Code = permission.Code,
                    Description = permission.Description,
                    IsActive = permission.IsActive,
                    Selected = assignedIds.Contains(permission.Id)
                })
                .ToList()
        };
    }

    private static RoleWriteData ToWriteData(RoleFormViewModel model) => new()
    {
        Name = model.Name,
        Description = model.Description,
        IsSystemRole = model.IsSystemRole,
        IsActive = model.IsActive
    };

    private static RoleFormViewModel ToFormModel(Role role) => new()
    {
        Id = role.Id,
        Name = role.Name,
        Description = role.Description,
        IsSystemRole = role.IsSystemRole,
        IsActive = role.IsActive
    };

    private static RoleListItemViewModel ToListItem(Role role, int permissionCount) => new()
    {
        Id = role.Id,
        Name = role.Name,
        Description = role.Description,
        IsSystemRole = role.IsSystemRole,
        IsActive = role.IsActive,
        PermissionCount = permissionCount
    };

    private static PermissionListItemViewModel ToPermissionListItem(Permission permission) => new()
    {
        Id = permission.Id,
        Code = permission.Code,
        Description = permission.Description,
        IsActive = permission.IsActive
    };

    private int GetCurrentUserId()
    {
        return int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var userId)
               && userId > 0
            ? userId
            : throw new InvalidOperationException("Your authenticated user ID is unavailable.");
    }
}
