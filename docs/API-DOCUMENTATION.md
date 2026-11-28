# JSON API

The application exposes these JSON endpoints alongside its existing MVC pages. Send JWTs
in the `Authorization: Bearer <token>` header for protected requests. API authentication
failures return `401` rather than redirecting to the MVC login page.

## Authentication (`/api/auth`)

| Method | Route | Access | Purpose |
|---|---|---|---|
| `POST` | `/api/auth/register` | Public | Register with `name`, `email`, and `password`; assigns the `Inventory Executive` role. |
| `POST` | `/api/auth/login` | Public | Authenticate with `email` and `password`; returns a JWT and account details. |
| `GET` | `/api/auth/me` | Bearer token | Return the current user's `id`, `name`, and `email`. |
| `POST` | `/api/auth/logout` | Bearer token | Revoke the current JWT. |
| `POST` | `/api/auth/change-password` | Bearer token | Change password with `currentPassword`, `newPassword`, and `confirmNewPassword`; revokes the current JWT. |
| `POST` | `/api/auth/assign-role` | `Roles.Role.Manage` permission | Assign a role using `targetUserId` and `roleName`. |

## User and permission management (`/api/admin`)

| Method | Route | Access | Purpose |
|---|---|---|---|
| `GET` | `/api/admin/users` | `Users.User.Manage` permission | List users and their role names. |
| `POST` | `/api/admin/users` | `Users.User.Manage` permission | Create a user; assigns `Inventory Executive`. |
| `PUT` | `/api/admin/users/{id}` | `Users.User.Manage` permission | Update a user's name and email. |
| `DELETE` | `/api/admin/users/{id}` | `Users.User.Manage` permission | Delete a user and their role assignments. |
| `GET` | `/api/admin/permissions` | `Roles.Role.Manage` permission | List permissions. |
| `GET` | `/api/admin/roles/{roleId}/permissions` | `Roles.Role.Manage` permission | List a role's permissions. |
| `POST` | `/api/admin/roles/{roleId}/permissions/{permissionId}` | `Roles.Role.Manage` permission | Assign a permission to a role. |
| `DELETE` | `/api/admin/roles/{roleId}/permissions/{permissionId}` | `Roles.Role.Manage` permission | Remove a permission from a role. |

Registration and login accept JSON bodies, for example:

```json
{
  "name": "Jane Doe",
  "email": "jane@example.com",
  "password": "Password123!"
}
```

Login returns a `token`; provide it as a bearer token on protected requests. User
registration uses the email address as the application's username because the public API
request shape does not include a separate username.

User profiles, role and permission mappings, and JWT revocation records are stored in SQL
Server. The app applies EF Core migrations on startup and seeds the default roles and
permissions. See [DATABASE-SETUP.md](./DATABASE-SETUP.md) for SQL Server configuration
and first-administrator setup.

Inventory, organisations, audit, maintenance, notifications, and test-email log records
also use this SQL Server database. Test-email records are not emails delivered to
recipients; an external email provider is not configured.

No default administrator account is created. New public registrations receive the
`Inventory Executive` role.
