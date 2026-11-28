using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Models.Assets;
using team_6_dotnet.Models.Audit;
using team_6_dotnet.Models.Categories;
using team_6_dotnet.Models.Maintenance;
using team_6_dotnet.Models.Notifications;
using team_6_dotnet.Models.Organisation;
using team_6_dotnet.Models.Roles;
using team_6_dotnet.Models.Users;

namespace team_6_dotnet.Data;

public sealed class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Permission> Permissions => Set<Permission>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();

    public DbSet<RevokedToken> RevokedTokens => Set<RevokedToken>();

    public DbSet<Asset> Assets => Set<Asset>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<AssetAssignment> AssetAssignments => Set<AssetAssignment>();

    public DbSet<AssetLifecycleEvent> AssetLifecycleEvents => Set<AssetLifecycleEvent>();

    public DbSet<StockThreshold> StockThresholds => Set<StockThreshold>();

    public DbSet<Organisation> Organisations => Set<Organisation>();

    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Username).HasMaxLength(80).IsRequired();
            entity.Property(user => user.FullName).HasMaxLength(120).IsRequired();
            entity.Property(user => user.Email).HasMaxLength(200).IsRequired();
            entity.Property(user => user.PasswordHash).HasMaxLength(200).IsRequired();
            entity.Property(user => user.CreatedAt).IsRequired();
            entity.Property(user => user.UpdatedAt).IsRequired();
            entity.HasIndex(user => user.Username).IsUnique();
            entity.HasIndex(user => user.Email).IsUnique();
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
            entity.HasKey(role => role.Id);
            entity.Property(role => role.Name).HasMaxLength(100).IsRequired();
            entity.Property(role => role.Description).HasMaxLength(500).IsRequired();
            entity.HasIndex(role => role.Name).IsUnique();
        });

        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("Permissions");
            entity.HasKey(permission => permission.Id);
            entity.Property(permission => permission.Module).HasMaxLength(100).IsRequired();
            entity.Property(permission => permission.Resource).HasMaxLength(100).IsRequired();
            entity.Property(permission => permission.Action).HasMaxLength(100).IsRequired();
            entity.Property(permission => permission.Code).HasMaxLength(200).IsRequired();
            entity.Property(permission => permission.Description).HasMaxLength(500).IsRequired();
            entity.HasIndex(permission => permission.Code).IsUnique();
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.Ignore(userRole => userRole.Id);
            entity.HasKey(userRole => new { userRole.UserId, userRole.RoleId });
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(userRole => userRole.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Role>()
                .WithMany()
                .HasForeignKey(userRole => userRole.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RolePermission>(entity =>
        {
            entity.ToTable("RolePermissions");
            entity.Ignore(rolePermission => rolePermission.Id);
            entity.HasKey(rolePermission => new { rolePermission.RoleId, rolePermission.PermissionId });
            entity.HasOne<Role>()
                .WithMany()
                .HasForeignKey(rolePermission => rolePermission.RoleId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Permission>()
                .WithMany()
                .HasForeignKey(rolePermission => rolePermission.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RevokedToken>(entity =>
        {
            entity.ToTable("RevokedTokens");
            entity.HasKey(token => token.Id);
            entity.Property(token => token.Jti).HasMaxLength(200).IsRequired();
            entity.Property(token => token.RevokedAt).IsRequired();
            entity.Property(token => token.ExpiresAt).IsRequired();
            entity.HasIndex(token => token.Jti).IsUnique();
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(120).IsRequired();
            entity.Property(category => category.Description).HasMaxLength(1000);
            entity.Property(category => category.CreatedAt).IsRequired();
            entity.Property(category => category.UpdatedAt).IsRequired();
            entity.HasIndex(category => category.Name).IsUnique();
        });

        modelBuilder.Entity<Asset>(entity =>
        {
            entity.ToTable("Assets");
            entity.HasKey(asset => asset.Id);
            entity.Property(asset => asset.AssetTag).HasMaxLength(80).IsRequired();
            entity.Property(asset => asset.Name).HasMaxLength(160).IsRequired();
            entity.Property(asset => asset.Description).HasMaxLength(2000);
            entity.Property(asset => asset.Status).HasConversion<string>().HasMaxLength(40);
            entity.Property(asset => asset.Condition).HasConversion<string>().HasMaxLength(40);
            entity.Property(asset => asset.Location).HasMaxLength(200);
            entity.Property(asset => asset.UnitCost).HasPrecision(18, 2);
            entity.Property(asset => asset.CreatedAt).IsRequired();
            entity.Property(asset => asset.UpdatedAt).IsRequired();
            entity.HasIndex(asset => asset.AssetTag).IsUnique();
            entity.HasOne<Category>()
                .WithMany()
                .HasForeignKey(asset => asset.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AssetAssignment>(entity =>
        {
            entity.ToTable("AssetAssignments");
            entity.HasKey(assignment => assignment.Id);
            entity.Property(assignment => assignment.Notes).HasMaxLength(2000);
            entity.HasOne(assignment => assignment.Asset)
                .WithMany(asset => asset.Assignments)
                .HasForeignKey(assignment => assignment.AssetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(assignment => assignment.AssetId)
                .IsUnique()
                .HasFilter("[ReturnedAt] IS NULL");
            entity.HasIndex(assignment => new { assignment.AssetId, assignment.AssignedAt });
        });

        modelBuilder.Entity<AssetLifecycleEvent>(entity =>
        {
            entity.ToTable("AssetLifecycleEvents");
            entity.HasKey(lifecycleEvent => lifecycleEvent.Id);
            entity.Property(lifecycleEvent => lifecycleEvent.FromStatus).HasConversion<string>().HasMaxLength(40);
            entity.Property(lifecycleEvent => lifecycleEvent.ToStatus).HasConversion<string>().HasMaxLength(40);
            entity.Property(lifecycleEvent => lifecycleEvent.Condition).HasConversion<string>().HasMaxLength(40);
            entity.Property(lifecycleEvent => lifecycleEvent.Reason).HasMaxLength(2000).IsRequired();
            entity.HasOne(lifecycleEvent => lifecycleEvent.Asset)
                .WithMany(asset => asset.LifecycleEvents)
                .HasForeignKey(lifecycleEvent => lifecycleEvent.AssetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(lifecycleEvent => new { lifecycleEvent.AssetId, lifecycleEvent.OccurredAt });
        });

        modelBuilder.Entity<StockThreshold>(entity =>
        {
            entity.ToTable("StockThresholds");
            entity.HasKey(threshold => threshold.Id);
            entity.HasOne(threshold => threshold.Asset)
                .WithOne(asset => asset.StockThreshold)
                .HasForeignKey<StockThreshold>(threshold => threshold.AssetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Category>()
                .WithMany()
                .HasForeignKey(threshold => threshold.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(threshold => threshold.AssetId).IsUnique().HasFilter("[AssetId] IS NOT NULL");
            entity.HasIndex(threshold => threshold.CategoryId).IsUnique().HasFilter("[CategoryId] IS NOT NULL");
        });

        modelBuilder.Entity<Organisation>(entity =>
        {
            entity.ToTable("Organisations");
            entity.HasKey(organisation => organisation.Id);
            entity.Property(organisation => organisation.Name).HasMaxLength(160).IsRequired();
            entity.Property(organisation => organisation.Code).HasMaxLength(40).IsRequired();
            entity.Property(organisation => organisation.ContactName).HasMaxLength(160);
            entity.Property(organisation => organisation.ContactEmail).HasMaxLength(200);
            entity.Property(organisation => organisation.ContactPhone).HasMaxLength(40);
            entity.Property(organisation => organisation.AddressLine1).HasMaxLength(200);
            entity.Property(organisation => organisation.AddressLine2).HasMaxLength(200);
            entity.Property(organisation => organisation.City).HasMaxLength(100);
            entity.Property(organisation => organisation.Region).HasMaxLength(100);
            entity.Property(organisation => organisation.PostalCode).HasMaxLength(30);
            entity.Property(organisation => organisation.Country).HasMaxLength(100);
            entity.HasIndex(organisation => organisation.Name).IsUnique();
            entity.HasIndex(organisation => organisation.Code).IsUnique();
        });

        modelBuilder.Entity<MaintenanceRecord>(entity =>
        {
            entity.ToTable("MaintenanceRecords");
            entity.HasKey(record => record.Id);
            entity.Property(record => record.Status).HasConversion<string>().HasMaxLength(40);
            entity.Property(record => record.Description).HasMaxLength(2000).IsRequired();
            entity.Property(record => record.AssignedTo).HasMaxLength(160);
            entity.Property(record => record.Cost).HasPrecision(18, 2);
            entity.Property(record => record.Notes).HasMaxLength(2000);
            entity.HasOne<Asset>()
                .WithMany()
                .HasForeignKey(record => record.AssetId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(record => new { record.AssetId, record.ScheduledDate });
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("AuditLogs");
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Action).HasMaxLength(100).IsRequired();
            entity.Property(entry => entry.EntityType).HasMaxLength(100);
            entity.Property(entry => entry.Description).HasMaxLength(2000);
            entity.Property(entry => entry.IpAddress).HasMaxLength(64);
            entity.Property(entry => entry.CorrelationId).HasMaxLength(128);
            entity.Property(entry => entry.FailureReason).HasMaxLength(500);
            entity.HasIndex(entry => new { entry.Timestamp, entry.Id });
            entity.HasIndex(entry => new { entry.EntityType, entry.EntityId });
            entity.HasIndex(entry => entry.ActorUserId);
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.ToTable("Notifications");
            entity.HasKey(notification => notification.Id);
            entity.Property(notification => notification.Title).HasMaxLength(200).IsRequired();
            entity.Property(notification => notification.Message).HasMaxLength(2000).IsRequired();
            entity.Property(notification => notification.Type).HasMaxLength(50).IsRequired();
            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(notification => notification.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(notification => new { notification.UserId, notification.CreatedAt });
        });

        modelBuilder.Entity<EmailMessage>(entity =>
        {
            entity.ToTable("EmailMessages");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.To).HasMaxLength(320).IsRequired();
            entity.Property(message => message.Subject).HasMaxLength(200).IsRequired();
            entity.Property(message => message.Body).HasMaxLength(4000).IsRequired();
            entity.HasIndex(message => message.SentAt);
        });
    }
}
