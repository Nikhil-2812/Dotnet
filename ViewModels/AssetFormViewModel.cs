using System.ComponentModel.DataAnnotations;

namespace team_6_dotnet.ViewModels;

/// <summary>
/// Create/edit form for an inventory asset.
/// Category is selected by ID; the Categories module owns Category records.
/// </summary>
public class AssetFormViewModel
{
    public int? Id { get; set; }

    [Required, StringLength(80)]
    public string AssetTag { get; set; } = string.Empty;

    [Required, StringLength(160)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int? CategoryId { get; set; }

    public bool IsSerialized { get; set; }

    [Range(0, int.MaxValue)]
    public int QuantityOnHand { get; set; }

    /// <summary>Available, Assigned, UnderMaintenance, Reserved, Retired, Lost.</summary>
    public string Status { get; set; } = "Available";

    /// <summary>Excellent, Good, Fair, Poor, Damaged.</summary>
    public string Condition { get; set; } = "Good";

    public string? Location { get; set; }

    public DateTime? PurchaseDate { get; set; }

    public DateTime? WarrantyEndDate { get; set; }

    [Range(0, double.MaxValue)]
    public decimal? UnitCost { get; set; }

    public bool IsSensitive { get; set; }

    public IList<CategoryOptionViewModel> Categories { get; set; } = new List<CategoryOptionViewModel>();
}
