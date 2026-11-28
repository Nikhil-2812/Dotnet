using System.ComponentModel.DataAnnotations;

namespace team_6_dotnet.Api.DTOs;

public class RegisterRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}

public sealed class CreateUserRequest : RegisterRequest
{
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; set; } = string.Empty;

    [Required, Compare(nameof(NewPassword))]
    public string ConfirmNewPassword { get; set; } = string.Empty;
}

public sealed class AssignRoleRequest
{
    [Range(1, int.MaxValue)]
    public int TargetUserId { get; set; }

    [Required, StringLength(100)]
    public string RoleName { get; set; } = string.Empty;
}

public sealed class UpdateUserRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = string.Empty;
}

public sealed class RegisterResponse
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }
}

public sealed class LoginResponse
{
    public string Message { get; init; } = string.Empty;

    public string Token { get; init; } = string.Empty;

    public DateTime ExpiresAt { get; init; }

    public int UserId { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;
}

public sealed class CurrentUserResponse
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;
}

public sealed class LogoutResponse
{
    public string Message { get; init; } = "Logout successful.";
}

public sealed class UserResponse
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
}

public sealed class PermissionResponse
{
    public int Id { get; init; }

    public string Module { get; init; } = string.Empty;

    public string Resource { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;
}
