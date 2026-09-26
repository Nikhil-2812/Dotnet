using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using team_6_dotnet.Services.Roles;

namespace team_6_dotnet.Services.Authorization;

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly IUserRoleService _userRoleService;
    private readonly IRolePermissionService _rolePermissionService;

    public PermissionAuthorizationHandler(
        IUserRoleService userRoleService,
        IRolePermissionService rolePermissionService)
    {
        ArgumentNullException.ThrowIfNull(userRoleService);
        ArgumentNullException.ThrowIfNull(rolePermissionService);
        _userRoleService = userRoleService;
        _rolePermissionService = rolePermissionService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId) || userId <= 0)
        {
            return;
        }

        var roles = await _userRoleService.GetRolesForUserAsync(userId).ConfigureAwait(false);
        foreach (var role in roles.Where(role => role.IsActive))
        {
            var permissions = await _rolePermissionService
                .GetPermissionsForRoleAsync(role.Id)
                .ConfigureAwait(false);
            if (permissions.Any(permission =>
                    permission.IsActive
                    && string.Equals(
                        permission.Code,
                        requirement.PermissionCode,
                        StringComparison.Ordinal)))
            {
                context.Succeed(requirement);
                return;
            }
        }
    }
}
