using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using team_6_dotnet.Data;
using team_6_dotnet.Extensions;
using team_6_dotnet.Services.Assets;
using team_6_dotnet.Services.Categories;
using team_6_dotnet.Services.Dashboard;
using team_6_dotnet.Services.Reports;
using team_6_dotnet.Services.Authentication;
using team_6_dotnet.Services.Users;
using team_6_dotnet.Services.Roles;
using team_6_dotnet.Services.Organisation;
using team_6_dotnet.Services.Notifications;
using team_6_dotnet.Services.Audit;
using team_6_dotnet.Services.Maintenance;
using team_6_dotnet.Services.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Configuration.AddApplicationAuthenticationConfiguration();
builder.Configuration.AddEnvironmentVariables();
builder.Services.AddApplicationAuthentication(
    builder.Configuration,
    requireStrongSigningKey:
        !builder.Environment.IsDevelopment() && !builder.Environment.IsEnvironment("Testing"));

builder.Services.TryAddSingleton<IInventoryPersistence, InMemoryInventoryPersistence>();
if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.TryAddSingleton<IUserPersistence, InMemoryUserPersistence>();
}
else
{
    throw new InvalidOperationException(
        "InMemoryUserPersistence is development/test infrastructure. Configure a durable IUserPersistence before running outside Development or Testing.");
}
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthenticationUserStore, UserAuthenticationStore>();
builder.Services.TryAddSingleton<IRolePersistence, InMemoryRolePersistence>();
builder.Services.TryAddSingleton<IOrganisationPersistence, InMemoryOrganisationPersistence>();
builder.Services.AddScoped<IOrganisationService, OrganisationService>();
builder.Services.TryAddSingleton<INotificationPersistence, InMemoryNotificationPersistence>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddSingleton<IEmailService, InMemoryEmailService>();
builder.Services.TryAddSingleton<IAuditPersistence, InMemoryAuditPersistence>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.TryAddSingleton<IMaintenancePersistence, InMemoryMaintenancePersistence>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IRolePermissionService, RolePermissionService>();
builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddScoped<IAuthenticationRoleLookup, UserRoleServiceAuthenticationRoleLookup>();
builder.Services.TryAddSingleton<ICategoryPersistence>(serviceProvider =>
    (ICategoryPersistence)serviceProvider.GetRequiredService<IInventoryPersistence>());
builder.Services.AddScoped<IAssetLifecycleService, AssetLifecycleService>();
builder.Services.AddScoped<IAssetService, AssetService>();
builder.Services.AddScoped<IAssetAssignmentService, AssetAssignmentService>();
builder.Services.AddScoped<ICategoryService, CategoryService>();
builder.Services.TryAddScoped<IDashboardService, DashboardService>();
builder.Services.TryAddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
builder.Services.AddAuthorization(options =>
{
    foreach (var permissionCode in PermissionCodes.All)
    {
        options.AddPolicy(permissionCode, policy =>
            policy.AddRequirements(new PermissionRequirement(permissionCode)));
    }
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
    var roleService = scope.ServiceProvider.GetRequiredService<IRoleService>();
    var userRoleService = scope.ServiceProvider.GetRequiredService<IUserRoleService>();

    var adminUser = (await userService.SearchAsync("admin").ConfigureAwait(false))
        .FirstOrDefault(user => string.Equals(user.Username, "admin", StringComparison.OrdinalIgnoreCase));
    var administratorRole = (await roleService.GetRolesAsync().ConfigureAwait(false))
        .FirstOrDefault(role => string.Equals(role.Name, "Administrator", StringComparison.OrdinalIgnoreCase));

    if (adminUser is not null
        && administratorRole is not null
        && !await userRoleService.HasRoleAsync(adminUser.Id, administratorRole.Id).ConfigureAwait(false))
    {
        await userRoleService.AssignRoleAsync(adminUser.Id, administratorRole.Id).ConfigureAwait(false);
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
