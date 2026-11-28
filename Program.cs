using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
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

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection must be configured for SQL Server.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<IUserPersistence, SqlUserPersistence>();
builder.Services.AddScoped<IRolePersistence, SqlRolePersistence>();
builder.Services.AddScoped<ITokenRevocationStore, SqlTokenRevocationStore>();

builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAuthenticationUserStore, UserAuthenticationStore>();
builder.Services.AddScoped<SqlInventoryPersistence>();
builder.Services.AddScoped<IInventoryPersistence>(services =>
    services.GetRequiredService<SqlInventoryPersistence>());
builder.Services.AddScoped<ICategoryPersistence>(services =>
    services.GetRequiredService<SqlInventoryPersistence>());
builder.Services.AddScoped<IOrganisationPersistence, SqlOrganisationPersistence>();
builder.Services.AddScoped<IOrganisationService, OrganisationService>();
builder.Services.AddScoped<INotificationPersistence, SqlNotificationPersistence>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmailService, SqlEmailService>();
builder.Services.AddScoped<IAuditPersistence, SqlAuditPersistence>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IMaintenancePersistence, SqlMaintenancePersistence>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IRolePermissionService, RolePermissionService>();
builder.Services.AddScoped<IUserRoleService, UserRoleService>();
builder.Services.AddScoped<IAuthenticationRoleLookup, UserRoleServiceAuthenticationRoleLookup>();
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

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.MigrateAsync().ConfigureAwait(false);
    await ApplicationDbSeeder.SeedAsync(dbContext).ConfigureAwait(false);
    await ApplicationDbSeeder.SeedAssetManagerAccountAsync(
        dbContext,
        builder.Configuration,
        app.Logger).ConfigureAwait(false);
}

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

app.MapControllers();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
