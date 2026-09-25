using System.ComponentModel.DataAnnotations;

namespace team_6_dotnet.ViewModels;

public sealed class OrganisationFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(160)]
    [Display(Name = "Organisation name")]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(40)]
    [Display(Name = "Organisation code")]
    public string Code { get; set; } = string.Empty;

    [StringLength(120)]
    [Display(Name = "Contact name")]
    public string? ContactName { get; set; }

    [EmailAddress, StringLength(200)]
    [Display(Name = "Contact email")]
    public string? ContactEmail { get; set; }

    [StringLength(40)]
    [Display(Name = "Contact phone")]
    public string? ContactPhone { get; set; }

    [StringLength(160)]
    [Display(Name = "Address line 1")]
    public string? AddressLine1 { get; set; }

    [StringLength(160)]
    [Display(Name = "Address line 2")]
    public string? AddressLine2 { get; set; }

    [StringLength(80)]
    public string? City { get; set; }

    [StringLength(80)]
    public string? Region { get; set; }

    [StringLength(30)]
    [Display(Name = "Postal code")]
    public string? PostalCode { get; set; }

    [StringLength(80)]
    public string? Country { get; set; }

    [Display(Name = "Active organisation")]
    public bool IsActive { get; set; } = true;
}

public sealed class OrganisationListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? ContactEmail { get; set; }

    public string? ContactPhone { get; set; }

    public bool IsActive { get; set; }
}

public sealed class OrganisationDetailsViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Code { get; set; } = string.Empty;

    public string? ContactName { get; set; }

    public string? ContactEmail { get; set; }

    public string? ContactPhone { get; set; }

    public string? AddressLine1 { get; set; }

    public string? AddressLine2 { get; set; }

    public string? City { get; set; }

    public string? Region { get; set; }

    public string? PostalCode { get; set; }

    public string? Country { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}