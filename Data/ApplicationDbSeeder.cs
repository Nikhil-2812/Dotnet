using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Models.Roles;
using team_6_dotnet.Models.Users;
using team_6_dotnet.Services.Authentication;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Roles;

namespace team_6_dotnet.Data;

public static class ApplicationDbSeeder
{
    private static readonly (string Name, string Description, bool IsSystemRole)[] DefaultRoles =
    [
        ("Administrator", "Full system administration access.", true),
        ("Inventory Manager", "Manage inventory and asset operations.", false),
        (PublicRegistrationRoleNames.AssetManager, "View and manage asset operations.", true),
        (PublicRegistrationRoleNames.InventoryExecutive, "View dashboards, assets, and categories.", true)
    ];

    private static readonly Permission[] DefaultPermissions =
    [
        new() { Module = "Dashboard", Resource = "Dashboard", Action = "View", Code = PermissionCodes.DashboardView, Description = "View dashboard analytics." },
        new() { Module = "Inventory", Resource = "Asset", Action = "View", Code = PermissionCodes.AssetView, Description = "View inventory assets." },
        new() { Module = "Inventory", Resource = "Asset", Action = "Manage", Code = PermissionCodes.AssetManage, Description = "Create, update, assign, and manage asset lifecycle." },
        new() { Module = "Inventory", Resource = "Category", Action = "View", Code = PermissionCodes.CategoryView, Description = "View asset categories." },
        new() { Module = "Inventory", Resource = "Category", Action = "Manage", Code = PermissionCodes.CategoryManage, Description = "Create and manage asset categories." },
        new() { Module = "Users", Resource = "User", Action = "Manage", Code = PermissionCodes.UserManage, Description = "Manage user accounts and role assignments." },
        new() { Module = "Users", Resource = "User Role", Action = "Manage", Code = PermissionCodes.UserRoleManage, Description = "View users and assign or revoke approved roles." },
        new() { Module = "Roles", Resource = "Role", Action = "Manage", Code = PermissionCodes.RoleManage, Description = "Manage roles and permissions." },
        new() { Module = "Organisation", Resource = "Organisation", Action = "Manage", Code = PermissionCodes.OrganisationManage, Description = "Manage organisation records." },
        new() { Module = "Reports", Resource = "Report", Action = "View", Code = PermissionCodes.ReportView, Description = "View and export inventory reports." },
        new() { Module = "Audit", Resource = "Log", Action = "View", Code = PermissionCodes.AuditView, Description = "View the application audit trail." },
        new() { Module = "Maintenance", Resource = "Record", Action = "View", Code = PermissionCodes.MaintenanceView, Description = "View maintenance records." },
        new() { Module = "Maintenance", Resource = "Record", Action = "Manage", Code = PermissionCodes.MaintenanceManage, Description = "Create and manage maintenance records." },
        new() { Module = "Notifications", Resource = "Email", Action = "Test", Code = PermissionCodes.TestEmail, Description = "Use the local test email tools." }
    ];

    private static readonly IReadOnlyDictionary<string, string[]> DefaultRolePermissions =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Administrator"] = PermissionCodes.All.ToArray(),
            ["Inventory Manager"] =
            [
                PermissionCodes.DashboardView,
                PermissionCodes.AssetView,
                PermissionCodes.AssetManage
            ],
            [PublicRegistrationRoleNames.AssetManager] =
            [
                PermissionCodes.DashboardView,
                PermissionCodes.AssetView,
                PermissionCodes.AssetManage,
                PermissionCodes.UserRoleManage
            ],
            [PublicRegistrationRoleNames.InventoryExecutive] =
            [
                PermissionCodes.DashboardView,
                PermissionCodes.AssetView,
                PermissionCodes.CategoryView
            ]
        };

    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        await using var transaction = await dbContext.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var defaultRole in DefaultRoles)
        {
            var exists = await dbContext.Roles.AnyAsync(
                role => role.Name == defaultRole.Name,
                cancellationToken).ConfigureAwait(false);
            if (!exists)
            {
                dbContext.Roles.Add(new Role
                {
                    Name = defaultRole.Name,
                    Description = defaultRole.Description,
                    IsSystemRole = defaultRole.IsSystemRole,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }
        }

        foreach (var defaultPermission in DefaultPermissions)
        {
            var exists = await dbContext.Permissions.AnyAsync(
                permission => permission.Code == defaultPermission.Code,
                cancellationToken).ConfigureAwait(false);
            if (!exists)
            {
                dbContext.Permissions.Add(new Permission
                {
                    Module = defaultPermission.Module,
                    Resource = defaultPermission.Resource,
                    Action = defaultPermission.Action,
                    Code = defaultPermission.Code,
                    Description = defaultPermission.Description,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        if (!await dbContext.RolePermissions.AnyAsync(cancellationToken).ConfigureAwait(false))
        {
            var roles = await dbContext.Roles
                .ToDictionaryAsync(role => role.Name, StringComparer.OrdinalIgnoreCase, cancellationToken)
                .ConfigureAwait(false);
            var permissions = await dbContext.Permissions
                .ToDictionaryAsync(permission => permission.Code, StringComparer.Ordinal, cancellationToken)
                .ConfigureAwait(false);

            foreach (var (roleName, permissionCodes) in DefaultRolePermissions)
            {
                var role = roles[roleName];
                foreach (var permissionCode in permissionCodes)
                {
                    dbContext.RolePermissions.Add(new RolePermission
                    {
                        RoleId = role.Id,
                        PermissionId = permissions[permissionCode].Id
                    });
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        var roleManagementPermission = await dbContext.Permissions
            .SingleAsync(permission => permission.Code == PermissionCodes.UserRoleManage, cancellationToken)
            .ConfigureAwait(false);
        var roleManagementRoleNames = new[]
        {
            "Administrator",
            PublicRegistrationRoleNames.AssetManager
        };
        foreach (var roleName in roleManagementRoleNames)
        {
            var role = await dbContext.Roles
                .SingleAsync(candidate => candidate.Name == roleName, cancellationToken)
                .ConfigureAwait(false);
            if (!await dbContext.RolePermissions.AnyAsync(
                    assignment => assignment.RoleId == role.Id
                        && assignment.PermissionId == roleManagementPermission.Id,
                    cancellationToken).ConfigureAwait(false))
            {
                dbContext.RolePermissions.Add(new RolePermission
                {
                    RoleId = role.Id,
                    PermissionId = roleManagementPermission.Id
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    public static async Task SeedAssetManagerAccountAsync(
        ApplicationDbContext dbContext,
        IConfiguration configuration,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(logger);

        var password = configuration["AssetManagerBootstrap:Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "The default Asset Manager account was not provisioned. Set AssetManagerBootstrap:Password in user-secrets or a trusted secret provider and restart the app.");
            return;
        }

        if (password.Length < 12)
        {
            throw new InvalidOperationException(
                "AssetManagerBootstrap:Password must contain at least 12 characters.");
        }

        var username = configuration["AssetManagerBootstrap:Username"]?.Trim();
        if (string.IsNullOrWhiteSpace(username))
        {
            username = "assetmanager";
        }

        var email = configuration["AssetManagerBootstrap:Email"]?.Trim();
        if (string.IsNullOrWhiteSpace(email))
        {
            email = "assetmanager@team6.local";
        }

        var usernameMatch = await dbContext.Users
            .SingleOrDefaultAsync(user => user.Username == username, cancellationToken)
            .ConfigureAwait(false);
        var emailMatch = await dbContext.Users
            .SingleOrDefaultAsync(user => user.Email == email, cancellationToken)
            .ConfigureAwait(false);
        if (usernameMatch is not null
            && emailMatch is not null
            && usernameMatch.Id != emailMatch.Id)
        {
            throw new InvalidOperationException(
                "The configured Asset Manager username and email belong to different accounts.");
        }

        var existingUser = usernameMatch ?? emailMatch;
        if (existingUser is not null
            && (!string.Equals(existingUser.Username, username, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(existingUser.Email, email, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException(
                "The configured Asset Manager username or email is already used by another account.");
        }

        var now = DateTime.UtcNow;
        if (existingUser is null)
        {
            existingUser = new User
            {
                Username = username,
                FullName = "Asset Manager",
                Email = email,
                PasswordHash = PasswordHashing.Hash(password),
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            };
            dbContext.Users.Add(existingUser);
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            logger.LogInformation("Created the configured default Asset Manager account {Username}.", username);
        }

        var assetManagerRole = await dbContext.Roles
            .SingleAsync(role => role.Name == PublicRegistrationRoleNames.AssetManager, cancellationToken)
            .ConfigureAwait(false);
        var assigned = await dbContext.UserRoles.AnyAsync(
            assignment => assignment.UserId == existingUser.Id && assignment.RoleId == assetManagerRole.Id,
            cancellationToken).ConfigureAwait(false);
        if (!assigned)
        {
            dbContext.UserRoles.Add(new UserRole
            {
                UserId = existingUser.Id,
                RoleId = assetManagerRole.Id
            });
            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
