using System.ComponentModel.DataAnnotations;

namespace team_6_dotnet.ViewModels;

public sealed class RegistrationViewModel
{
    [Required, StringLength(120, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(80, MinimumLength = 3)]
    [RegularExpression(
        @"^[A-Za-z0-9][A-Za-z0-9._-]*$",
        ErrorMessage = "Use letters, numbers, periods, underscores, or hyphens for your username.")]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(200)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 8)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [Display(Name = "Confirm password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required, Range(1, int.MaxValue, ErrorMessage = "Choose a role.")]
    [Display(Name = "Role")]
    public int RoleId { get; set; }

    public IList<RegistrationRoleOption> AvailableRoles { get; set; } = new List<RegistrationRoleOption>();
}

public sealed class RegistrationRoleOption
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;
}
