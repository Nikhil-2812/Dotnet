using System.ComponentModel.DataAnnotations;

namespace team_6_dotnet.ViewModels;

public sealed class RoleFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "System role")]
    public bool IsSystemRole { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class RoleListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsSystemRole { get; set; }

    public bool IsActive { get; set; }

    public int PermissionCount { get; set; }
}

public sealed class RoleDetailsViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsSystemRole { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public IList<PermissionListItemViewModel> Permissions { get; set; } = new List<PermissionListItemViewModel>();
}

public sealed class PermissionListItemViewModel
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; }
}

public sealed class RolePermissionViewModel
{
    public int RoleId { get; set; }

    public string RoleName { get; set; } = string.Empty;

    public bool IsSystemRole { get; set; }

    public IList<PermissionSelectionViewModel> Permissions { get; set; } = new List<PermissionSelectionViewModel>();
}

public sealed class PermissionSelectionViewModel
{
    public int Id { get; set; }

    public string Module { get; set; } = string.Empty;

    public string Resource { get; set; } = string.Empty;

    public string Action { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public bool Selected { get; set; }
}
