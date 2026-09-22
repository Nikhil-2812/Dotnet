namespace team_6_dotnet.Models.Assets;

/// <summary>
/// Inventory-owned asset. Category and current assignee are primitive IDs until those modules exist.
/// </summary>
public class Asset
{
    public int Id { get; set; }

    public string AssetTag { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Foreign key only. Category entity belongs to the Categories module.</summary>
    public int? CategoryId { get; set; }

    public bool IsSerialized { get; set; }

    public int QuantityOnHand { get; set; }

    public AssetStatus Status { get; set; }

    public AssetCondition Condition { get; set; }

    public string? Location { get; set; }

    public DateTime? PurchaseDate { get; set; }

    public DateTime? WarrantyEndDate { get; set; }

    public decimal? UnitCost { get; set; }

    /// <summary>Foreign key only. User entity belongs to the Users module.</summary>
    public int? CurrentAssigneeUserId { get; set; }

    public bool IsSensitive { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<AssetAssignment> Assignments { get; set; } = new List<AssetAssignment>();

    public ICollection<AssetLifecycleEvent> LifecycleEvents { get; set; } = new List<AssetLifecycleEvent>();

    public StockThreshold? StockThreshold { get; set; }
}
