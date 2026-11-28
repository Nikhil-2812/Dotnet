# SQL Server setup

The application uses the SQL Server database configured by
`ConnectionStrings:DefaultConnection`. The local default points to
`Team6DotNetDb` on `localhost` using Windows integrated authentication.

1. Install/start SQL Server and grant the Windows account running the app permission to
   create databases (for the first run) and read/write the database.
2. For other environments, set `ConnectionStrings__DefaultConnection` to the
   environment-specific SQL Server connection string through a trusted configuration
   provider. Do not commit credentials.
3. Start the app. It applies the checked-in EF Core migrations and seeds the application's
   default roles and permissions.
4. To add sample inventory and business records, open `docs/DEMO-DATA.sql` in SSMS,
   select `Team6DotNetDb`, and execute the script. It safely inserts missing demo
   categories, assets, stock thresholds, maintenance records, and organisations; it
   does not create login accounts or alter existing records. The script can be rerun
   without duplicating its sample rows.
5. Configure the initial password for the separate Asset Manager account in local
   development user-secrets (use a unique password with at least 12 characters):

   ```powershell
   dotnet user-secrets set "AssetManagerBootstrap:Password" "<your-private-password>" --project .\team-6-dotnet.csproj
   ```

   The account uses username `assetmanager` and email `assetmanager@team6.local` by
   default. On the next app start it is created if missing and assigned the Asset
   Manager role. The password is hashed before SQL storage and is not reset on later
   starts. For production, provide the password through a trusted secret provider.
6. Register an account, then use SQL Server Management Studio (SSMS) or a trusted SQL
   admin tool to grant that user the Administrator role if administrative access is needed:

   ```sql
   INSERT INTO dbo.UserRoles (UserId, RoleId)
   SELECT u.Id, r.Id
   FROM dbo.Users AS u
   CROSS JOIN dbo.Roles AS r
   WHERE u.Email = N'admin@example.com'
     AND r.Name = N'Administrator'
     AND NOT EXISTS (
         SELECT 1
         FROM dbo.UserRoles AS existing
         WHERE existing.UserId = u.Id
           AND existing.RoleId = r.Id
     );
   ```

User profiles, password hashes, role/permission mappings, revoked JWT identifiers,
assets, categories, assignments, lifecycle history, stock thresholds, organisations,
maintenance records, audit logs, notifications, and test-email records are stored in
SQL Server. Test-email records are a local log only; no email is sent by an external
provider.

Public sign-up creates only Inventory Executive accounts. The default Asset Manager
can view the user list and assign or revoke only the Inventory Manager and Asset
Manager roles; it cannot edit permission definitions or manage user accounts. An
Administrator retains full role and user management.

Data previously held by in-memory stores is not automatically transferred into SQL
Server. That data disappears when its old application process stops; re-enter any
business records you need to keep.
