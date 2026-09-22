namespace team_6_dotnet.Models.Assets;

/// <summary>
/// Low-stock threshold scoped to an asset or a category ID. Category navigation is owned elsewhere.
/// </summary>
public class StockThreshold
{
    public int Id { get; set; }

    public int? AssetId { get; set; }

    /// <summary>Foreign key only. Category entity belongs to the Categories module.</summary>
    public int? CategoryId { get; set; }

    public int LowStockQuantity { get; set; }

    public int? ReorderQuantityHint { get; set; }

    public Asset? Asset { get; set; }
}
