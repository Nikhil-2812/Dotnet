using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Api.DTOs;
using team_6_dotnet.Models.Roles;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Roles;
using team_6_dotnet.Services.Users;

namespace team_6_dotnet.Controllers.Api;

[ApiController]
[Route("api/admin")]
[Authorize]
public sealed class AdminController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IUserRoleService _userRoleService;
    private readonly IRoleService _roleService;
    private readonly IPermissionService _permissionService;
    private readonly IRolePermissionService _rolePermissionService;

    public AdminController(
        IUserService userService,
        IUserRoleService userRoleService,
        IRoleService roleService,
        IPermissionService permissionService,
        IRolePermissionService rolePermissionService)
    {
        ArgumentNullException.ThrowIfNull(userService);
        ArgumentNullException.ThrowIfNull(userRoleService);
        ArgumentNullException.ThrowIfNull(roleService);
        ArgumentNullException.ThrowIfNull(permissionService);
        ArgumentNullException.ThrowIfNull(rolePermissionService);

        _userService = userService;
        _userRoleService = userRoleService;
        _roleService = roleService;
        _permissionService = permissionService;
        _rolePermissionService = rolePermissionService;
    }

    [HttpGet("users")]
    [Authorize(Policy = PermissionCodes.UserManage)]
    [ProducesResponseType(typeof(IReadOnlyList<UserResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var users = await _userService.SearchAsync(null, cancellationToken: cancellationToken).ConfigureAwait(false);
        var responses = new List<UserResponse>(users.Count);
        foreach (var user in users)
        {
            var details = await _userService.GetUserByIdAsync(user.Id, cancellationToken).ConfigureAwait(false);
            if (details is not null)
            {
                responses.Add(await ToUserResponseAsync(details, cancellationToken).ConfigureAwait(false));
            }
        }

        return Ok(responses);
    }

    [HttpPost("users")]
    [Authorize(Policy = PermissionCodes.UserManage)]
    [ProducesResponseType(typeof(RegisterResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateUser(
        [FromBody] CreateUserRequest request,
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

    [HttpPut("users/{id:int}")]
    [Authorize(Policy = PermissionCodes.UserManage)]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateUser(
        int id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (user is null)
        {
            return NotFound(new { message = $"User with ID {id} was not found." });
        }

        var allUsers = await _userService.SearchAsync(null, cancellationToken: cancellationToken).ConfigureAwait(false);
        if (allUsers.Any(candidate =>
                candidate.Id != id
                && (string.Equals(candidate.Email, request.Email, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(candidate.Username, request.Email, StringComparison.OrdinalIgnoreCase))))
        {
            return Conflict(new { message = "An account with that email already exists." });
        }

        try
        {
            await _userService.UpdateAsync(id, new UserWriteData
            {
                Username = request.Email,
                FullName = request.Name,
                Email = request.Email,
                IsActive = user.IsActive
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        var updatedUser = await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return updatedUser is null
            ? NotFound()
            : Ok(await ToUserResponseAsync(updatedUser, cancellationToken).ConfigureAwait(false));
    }

    [HttpDelete("users/{id:int}")]
    [Authorize(Policy = PermissionCodes.UserManage)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(int id, CancellationToken cancellationToken)
    {
        if (await _userService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false) is null)
        {
            return NotFound(new { message = $"User with ID {id} was not found." });
        }

        var roles = await _userRoleService.GetRolesForUserAsync(id, cancellationToken).ConfigureAwait(false);
        foreach (var role in roles)
        {
            await _userRoleService.RevokeRoleAsync(id, role.Id, cancellationToken).ConfigureAwait(false);
        }

        await _userService.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        return Ok(new { message = $"User ID {id} deleted successfully." });
    }

    [HttpGet("permissions")]
    [Authorize(Policy = PermissionCodes.RoleManage)]
    [ProducesResponseType(typeof(IReadOnlyList<PermissionResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPermissions(CancellationToken cancellationToken)
    {
        var permissions = await _permissionService.GetPermissionsAsync(cancellationToken).ConfigureAwait(false);
        return Ok(permissions.Select(ToPermissionResponse).ToList());
    }

    [HttpGet("roles/{roleId:int}/permissions")]
    [Authorize(Policy = PermissionCodes.RoleManage)]
    [ProducesResponseType(typeof(IReadOnlyList<PermissionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRolePermissions(int roleId, CancellationToken cancellationToken)
    {
        if (await _roleService.GetRoleByIdAsync(roleId, cancellationToken).ConfigureAwait(false) is null)
        {
            return NotFound(new { message = $"Role with ID {roleId} was not found." });
        }

        var permissions = await _rolePermissionService
            .GetPermissionsForRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
        return Ok(permissions.Select(ToPermissionResponse).ToList());
    }

    [HttpPost("roles/{roleId:int}/permissions/{permissionId:int}")]
    [Authorize(Policy = PermissionCodes.RoleManage)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AssignPermissionToRole(
        int roleId,
        int permissionId,
        CancellationToken cancellationToken)
    {
        var role = await _roleService.GetRoleByIdAsync(roleId, cancellationToken).ConfigureAwait(false);
        if (role is null)
        {
            return NotFound(new { message = $"Role with ID {roleId} was not found." });
        }

        if (await _permissionService.GetPermissionByIdAsync(permissionId, cancellationToken).ConfigureAwait(false) is null)
        {
            return NotFound(new { message = $"Permission with ID {permissionId} was not found." });
        }

        var currentPermissions = await _rolePermissionService
            .GetPermissionsForRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
        if (currentPermissions.Any(permission => permission.Id == permissionId))
        {
            return Conflict(new { message = "The permission is already assigned to this role." });
        }

        try
        {
            await SetRolePermissionsAsync(roleId, currentPermissions, permissionId, add: true, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        return Ok(new { message = "Permission assigned to role successfully." });
    }

    [HttpDelete("roles/{roleId:int}/permissions/{permissionId:int}")]
    [Authorize(Policy = PermissionCodes.RoleManage)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemovePermissionFromRole(
        int roleId,
        int permissionId,
        CancellationToken cancellationToken)
    {
        var role = await _roleService.GetRoleByIdAsync(roleId, cancellationToken).ConfigureAwait(false);
        if (role is null)
        {
            return NotFound(new { message = $"Role with ID {roleId} was not found." });
        }

        var currentPermissions = await _rolePermissionService
            .GetPermissionsForRoleAsync(roleId, cancellationToken).ConfigureAwait(false);
        if (!currentPermissions.Any(permission => permission.Id == permissionId))
        {
            return NotFound(new { message = "The permission assignment was not found." });
        }

        try
        {
            await SetRolePermissionsAsync(roleId, currentPermissions, permissionId, add: false, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }

        return Ok(new { message = "Permission removed from role successfully." });
    }

    private async Task<UserResponse> ToUserResponseAsync(
        UserDetails user,
        CancellationToken cancellationToken)
    {
        var roles = await _userRoleService.GetRolesForUserAsync(user.Id, cancellationToken).ConfigureAwait(false);
        return new UserResponse
        {
            Id = user.Id,
            Name = user.FullName,
            Email = user.Email,
            CreatedAt = user.CreatedAt,
            Roles = roles.Select(role => role.Name).ToList()
        };
    }

    private async Task SetRolePermissionsAsync(
        int roleId,
        IReadOnlyList<Permission> currentPermissions,
        int permissionId,
        bool add,
        CancellationToken cancellationToken)
    {
        var permissionIds = currentPermissions.Select(permission => permission.Id).ToHashSet();
        if (add)
        {
            permissionIds.Add(permissionId);
        }
        else
        {
            permissionIds.Remove(permissionId);
        }

        await _rolePermissionService
            .SetPermissionsAsync(roleId, permissionIds.ToList(), cancellationToken).ConfigureAwait(false);
    }

    private static PermissionResponse ToPermissionResponse(Permission permission) => new()
    {
        Id = permission.Id,
        Module = permission.Module,
        Resource = permission.Resource,
        Action = permission.Action,
        Code = permission.Code,
        Description = permission.Description
    };
}
