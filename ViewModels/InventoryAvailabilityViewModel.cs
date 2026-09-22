namespace team_6_dotnet.ViewModels;

/// <summary>
/// Availability snapshot for one asset or a filtered inventory summary.
/// </summary>
public class InventoryAvailabilityViewModel
{
    public int? AssetId { get; set; }

    public bool IsAvailable { get; set; }

    public int QuantityAvailable { get; set; }

    public int QuantityOnHand { get; set; }

    public string Status { get; set; } = string.Empty;

    /// <summary>Why the asset is or is not available (status, assignment, quantity).</summary>
    public string Explanation { get; set; } = string.Empty;
}
