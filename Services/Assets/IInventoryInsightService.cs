namespace team_6_dotnet.Services.Assets;

/// <summary>
/// Inventory-owned contract for transparent, rule-based stock and risk insights.
/// No machine learning and no automatic purchasing.
/// Thresholds are numeric inventory data; Category details come from the Categories module later.
/// </summary>
public interface IInventoryInsightService
{
    /// <summary>
    /// Detects assets or category-scoped stock at or below a configured quantity threshold.
    /// </summary>
    Task<IReadOnlyList<LowStockFinding>> DetectLowStockAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Builds reorder recommendations with a human-readable reason. Must not place orders.
    /// </summary>
    Task<IReadOnlyList<ReorderRecommendation>> GenerateReorderRecommendationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Calculates a rule-based risk/condition indication and the explanation for that result.
    /// </summary>
    Task<AssetRiskIndication> CalculateRiskAsync(int assetId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Low-stock finding. Thresholds may be asset- or category-scoped by ID.
/// </summary>
public sealed class LowStockFinding
{
    public int? AssetId { get; init; }

    public int? CategoryId { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public int QuantityOnHand { get; init; }

    public int LowStockThreshold { get; init; }

    /// <summary>Plain-language explanation of why this is low stock.</summary>
    public string Reason { get; init; } = string.Empty;
}

/// <summary>
/// Suggested restock quantity. Informational only; implementations must not purchase stock.
/// </summary>
public sealed class ReorderRecommendation
{
    public int? AssetId { get; init; }

    public int? CategoryId { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public int QuantityOnHand { get; init; }

    public int LowStockThreshold { get; init; }

    public int SuggestedReorderQuantity { get; init; }

    /// <summary>Transparent rule explanation, e.g. on-hand vs threshold.</summary>
    public string Reason { get; init; } = string.Empty;
}

/// <summary>
/// Transparent risk result. Intended levels: Low, Medium, High.
/// </summary>
public sealed class AssetRiskIndication
{
    public int AssetId { get; init; }

    public string Level { get; init; } = string.Empty;

    public string Condition { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    /// <summary>Which rule matched first (no black-box score).</summary>
    public string Reason { get; init; } = string.Empty;
}
