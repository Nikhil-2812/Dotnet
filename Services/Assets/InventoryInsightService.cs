using team_6_dotnet.Models.Assets;

namespace team_6_dotnet.Services.Assets;

/// <summary>
/// Rule-based stock and risk insights. Does not purchase stock and does not use machine learning.
/// </summary>
public sealed class InventoryInsightService : IInventoryInsightService
{
    private readonly IInventoryPersistence _persistence;

    public InventoryInsightService(IInventoryPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<IReadOnlyList<LowStockFinding>> DetectLowStockAsync(CancellationToken cancellationToken = default)
    {
        var assets = await _persistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        var thresholds = await _persistence.GetStockThresholdsAsync(cancellationToken).ConfigureAwait(false);
        return InventoryInsightRules.DetectLowStock(assets, thresholds);
    }

    public async Task<IReadOnlyList<ReorderRecommendation>> GenerateReorderRecommendationsAsync(
        CancellationToken cancellationToken = default)
    {
        var assets = await _persistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        var thresholds = await _persistence.GetStockThresholdsAsync(cancellationToken).ConfigureAwait(false);
        return InventoryInsightRules.RecommendReorders(assets, thresholds);
    }

    public async Task<AssetRiskIndication> CalculateRiskAsync(int assetId, CancellationToken cancellationToken = default)
    {
        var asset = await _persistence.GetAssetByIdAsync(assetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {assetId} was not found.");
        var open = await _persistence.GetOpenAssignmentForAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        return InventoryInsightRules.CalculateRisk(asset, open, DateTime.UtcNow);
    }
}

internal static class InventoryInsightRules
{
    public static IReadOnlyList<LowStockFinding> DetectLowStock(
        IReadOnlyList<Asset> assets,
        IReadOnlyList<StockThreshold> thresholds)
    {
        var findings = new List<LowStockFinding>();
        foreach (var threshold in thresholds)
        {
            if (threshold.LowStockQuantity < 0)
            {
                continue;
            }

            if (threshold.AssetId is int assetId)
            {
                var asset = assets.FirstOrDefault(item => item.Id == assetId);
                if (asset is null || asset.IsSerialized)
                {
                    continue;
                }

                if (asset.Status is AssetStatus.Retired or AssetStatus.Lost)
                {
                    continue;
                }

                if (asset.QuantityOnHand <= threshold.LowStockQuantity)
                {
                    findings.Add(new LowStockFinding
                    {
                        AssetId = asset.Id,
                        CategoryId = asset.CategoryId,
                        DisplayName = asset.Name,
                        QuantityOnHand = asset.QuantityOnHand,
                        LowStockThreshold = threshold.LowStockQuantity,
                        Reason =
                            $"On-hand quantity {asset.QuantityOnHand} is at or below the low-stock threshold of {threshold.LowStockQuantity}."
                    });
                }

                continue;
            }

            if (threshold.CategoryId is int categoryId)
            {
                var group = assets
                    .Where(item =>
                        item.CategoryId == categoryId
                        && !item.IsSerialized
                        && item.Status is not AssetStatus.Retired and not AssetStatus.Lost)
                    .ToList();
                var quantityOnHand = group.Sum(item => item.QuantityOnHand);
                if (quantityOnHand <= threshold.LowStockQuantity)
                {
                    findings.Add(new LowStockFinding
                    {
                        AssetId = null,
                        CategoryId = categoryId,
                        DisplayName = $"Category {categoryId}",
                        QuantityOnHand = quantityOnHand,
                        LowStockThreshold = threshold.LowStockQuantity,
                        Reason =
                            $"Category {categoryId} on-hand quantity {quantityOnHand} is at or below the low-stock threshold of {threshold.LowStockQuantity}."
                    });
                }
            }
        }

        return findings;
    }

    public static IReadOnlyList<ReorderRecommendation> RecommendReorders(
        IReadOnlyList<Asset> assets,
        IReadOnlyList<StockThreshold> thresholds)
    {
        var recommendations = new List<ReorderRecommendation>();
        var thresholdByFinding = thresholds.ToList();

        foreach (var threshold in thresholdByFinding)
        {
            var matching = DetectLowStock(assets, new[] { threshold });
            foreach (var finding in matching)
            {
                var suggested = SuggestedQuantity(finding.QuantityOnHand, threshold);
                recommendations.Add(new ReorderRecommendation
                {
                    AssetId = finding.AssetId,
                    CategoryId = finding.CategoryId,
                    DisplayName = finding.DisplayName,
                    QuantityOnHand = finding.QuantityOnHand,
                    LowStockThreshold = finding.LowStockThreshold,
                    SuggestedReorderQuantity = suggested,
                    Reason =
                        $"{finding.Reason} Suggested restock quantity is {suggested} (informational only; no purchase order is created)."
                });
            }
        }

        return recommendations;
    }

    public static AssetRiskIndication CalculateRisk(Asset asset, AssetAssignment? openAssignment, DateTime utcNow)
    {
        if (asset.Status == AssetStatus.Lost || asset.Condition == AssetCondition.Damaged)
        {
            return Indication(asset, "High", "Lost status or Damaged condition.");
        }

        if (asset.Status == AssetStatus.UnderMaintenance && asset.Condition == AssetCondition.Poor)
        {
            return Indication(asset, "High", "UnderMaintenance status combined with Poor condition.");
        }

        if (asset.WarrantyEndDate is DateTime warrantyEnd
            && warrantyEnd.Date < utcNow.Date
            && asset.Condition is AssetCondition.Fair or AssetCondition.Poor)
        {
            return Indication(asset, "Medium", "Warranty has expired and condition is Fair or Poor.");
        }

        if (openAssignment is { ReturnedAt: null, DueAt: DateTime dueAt } && dueAt < utcNow)
        {
            return Indication(asset, "Medium", "Open assignment is overdue.");
        }

        return Indication(asset, "Low", "No high or medium risk rule matched.");
    }

    private static int SuggestedQuantity(int quantityOnHand, StockThreshold threshold)
    {
        if (threshold.ReorderQuantityHint is int hint && hint > 0)
        {
            return hint;
        }

        var deficit = threshold.LowStockQuantity - quantityOnHand;
        return deficit > 0 ? deficit : 1;
    }

    private static AssetRiskIndication Indication(Asset asset, string level, string reason)
    {
        return new AssetRiskIndication
        {
            AssetId = asset.Id,
            Level = level,
            Condition = asset.Condition.ToString(),
            Status = asset.Status.ToString(),
            Reason = reason
        };
    }
}
