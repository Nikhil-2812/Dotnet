using team_6_dotnet.Models.Assets;

namespace team_6_dotnet.Services.Assets;

/// <summary>
/// Persistence port for inventory aggregates. A later adapter should implement this with the
/// shared DbContext. This module does not ship an in-memory or fake database.
/// </summary>
public interface IInventoryPersistence
{
    Task<IReadOnlyList<Asset>> GetAssetsAsync(CancellationToken cancellationToken = default);

    Task<Asset?> GetAssetByIdAsync(int assetId, CancellationToken cancellationToken = default);

    Task<Asset?> GetAssetByTagAsync(string assetTag, CancellationToken cancellationToken = default);

    Task<int> AddAssetAsync(Asset asset, CancellationToken cancellationToken = default);

    Task UpdateAssetAsync(Asset asset, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssetAssignment>> GetAssignmentsForAssetAsync(int assetId, CancellationToken cancellationToken = default);

    Task<AssetAssignment?> GetAssignmentByIdAsync(int assignmentId, CancellationToken cancellationToken = default);

    Task<AssetAssignment?> GetOpenAssignmentForAssetAsync(int assetId, CancellationToken cancellationToken = default);

    Task AddAssignmentAsync(AssetAssignment assignment, CancellationToken cancellationToken = default);

    Task UpdateAssignmentAsync(AssetAssignment assignment, CancellationToken cancellationToken = default);

    Task AppendLifecycleEventAsync(AssetLifecycleEvent lifecycleEvent, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssetLifecycleEvent>> GetLifecycleEventsForAssetAsync(int assetId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StockThreshold>> GetStockThresholdsAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Inventory queries and lifecycle-safe mutations. Persistence is supplied by <see cref="IInventoryPersistence"/>.
/// </summary>
public sealed class AssetService : IAssetService
{
    private readonly IInventoryPersistence _persistence;
    private readonly IAssetLifecycleService _lifecycle;

    public AssetService(IInventoryPersistence persistence, IAssetLifecycleService lifecycle)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(lifecycle);
        _persistence = persistence;
        _lifecycle = lifecycle;
    }

    public async Task<IReadOnlyList<AssetSummary>> GetAssetsAsync(CancellationToken cancellationToken = default)
    {
        var assets = await _persistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        return assets.Select(InventoryMapping.ToSummary).ToList();
    }

    public async Task<AssetSummary?> GetAssetByIdAsync(int assetId, CancellationToken cancellationToken = default)
    {
        var asset = await _persistence.GetAssetByIdAsync(assetId, cancellationToken).ConfigureAwait(false);
        return asset is null ? null : InventoryMapping.ToSummary(asset);
    }

    public async Task<IReadOnlyList<AssetSummary>> SearchAsync(string? query, CancellationToken cancellationToken = default)
    {
        var assets = await _persistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(query))
        {
            return assets.Select(InventoryMapping.ToSummary).ToList();
        }

        var term = query.Trim();
        return assets
            .Where(asset =>
                asset.AssetTag.Contains(term, StringComparison.OrdinalIgnoreCase)
                || asset.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Select(InventoryMapping.ToSummary)
            .ToList();
    }

    public async Task<IReadOnlyList<AssetSummary>> FilterAsync(AssetFilterCriteria criteria, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var assets = await _persistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        IEnumerable<Asset> query = assets;

        if (!string.IsNullOrWhiteSpace(criteria.Query))
        {
            var term = criteria.Query.Trim();
            query = query.Where(asset =>
                asset.AssetTag.Contains(term, StringComparison.OrdinalIgnoreCase)
                || asset.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        if (criteria.CategoryId is int categoryId)
        {
            query = query.Where(asset => asset.CategoryId == categoryId);
        }

        if (criteria.Status is not null)
        {
            if (!InventoryRules.TryParseStatus(criteria.Status, out var status))
            {
                return Array.Empty<AssetSummary>();
            }

            query = query.Where(asset => asset.Status == status);
        }

        if (criteria.Condition is not null)
        {
            if (!InventoryRules.TryParseCondition(criteria.Condition, out var condition))
            {
                return Array.Empty<AssetSummary>();
            }

            query = query.Where(asset => asset.Condition == condition);
        }

        if (criteria.AssigneeUserId is int assigneeUserId)
        {
            query = query.Where(asset => asset.CurrentAssigneeUserId == assigneeUserId);
        }

        if (criteria.AvailableOnly == true)
        {
            query = query.Where(InventoryRules.IsIssuable);
        }

        if (criteria.LowStockOnly == true)
        {
            var thresholds = await _persistence.GetStockThresholdsAsync(cancellationToken).ConfigureAwait(false);
            var findings = InventoryInsightRules.DetectLowStock(assets, thresholds);
            var lowStockAssetIds = findings
                .Where(finding => finding.AssetId is not null)
                .Select(finding => finding.AssetId!.Value)
                .ToHashSet();
            var lowStockCategoryIds = findings
                .Where(finding => finding.AssetId is null && finding.CategoryId is not null)
                .Select(finding => finding.CategoryId!.Value)
                .ToHashSet();
            query = query.Where(asset =>
                lowStockAssetIds.Contains(asset.Id)
                || (asset.CategoryId is int category && lowStockCategoryIds.Contains(category)
                    && !asset.IsSerialized
                    && asset.Status is not AssetStatus.Retired and not AssetStatus.Lost));
        }

        return query.Select(InventoryMapping.ToSummary).ToList();
    }

    public async Task<int> CreateAsync(AssetWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        var now = DateTime.UtcNow;
        var status = InventoryRules.ParseStatus(data.Status);
        var condition = InventoryRules.ParseCondition(data.Condition);
        if (status == AssetStatus.Assigned)
        {
            throw new InvalidOperationException("An asset cannot be created as Assigned. Use assignment after create.");
        }

        var asset = new Asset();
        ApplyWriteData(asset, data, status, condition, preserveAssignee: false);
        asset.CurrentAssigneeUserId = null;
        asset.CreatedAt = now;
        asset.UpdatedAt = now;

        await EnsureUniqueTagAsync(asset.AssetTag, exceptAssetId: null, cancellationToken).ConfigureAwait(false);

        var id = await _persistence.AddAssetAsync(asset, cancellationToken).ConfigureAwait(false);
        await _lifecycle.RecordEventAsync(
            new AssetLifecycleEventData
            {
                AssetId = id,
                ToStatus = asset.Status.ToString(),
                Condition = asset.Condition.ToString(),
                OccurredAt = now,
                Reason = "Asset created."
            },
            cancellationToken).ConfigureAwait(false);

        return id;
    }

    public async Task UpdateAsync(int assetId, AssetWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        var asset = await RequireAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        var previousStatus = asset.Status;
        var previousCondition = asset.Condition;
        var status = InventoryRules.ParseStatus(data.Status);
        var condition = InventoryRules.ParseCondition(data.Condition);

        if (status == AssetStatus.Assigned && asset.CurrentAssigneeUserId is null)
        {
            throw new InvalidOperationException("Status Assigned requires an open assignment. Use IAssetAssignmentService.");
        }

        await EnsureUniqueTagAsync(InventoryRules.NormalizeRequired(data.AssetTag, nameof(data.AssetTag)), assetId, cancellationToken)
            .ConfigureAwait(false);

        ApplyWriteData(asset, data, status, condition, preserveAssignee: true);
        asset.UpdatedAt = DateTime.UtcNow;

        await _persistence.UpdateAssetAsync(asset, cancellationToken).ConfigureAwait(false);

        if (previousStatus != asset.Status || previousCondition != asset.Condition)
        {
            await _lifecycle.RecordEventAsync(
                new AssetLifecycleEventData
                {
                    AssetId = asset.Id,
                    FromStatus = previousStatus.ToString(),
                    ToStatus = asset.Status.ToString(),
                    Condition = asset.Condition.ToString(),
                    OccurredAt = asset.UpdatedAt,
                    Reason = "Asset updated."
                },
                cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task RetireAsync(int assetId, string? reason, CancellationToken cancellationToken = default)
    {
        var asset = await RequireAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        var fromStatus = asset.Status;
        var now = DateTime.UtcNow;
        var eventReason = string.IsNullOrWhiteSpace(reason) ? "Asset retired." : reason.Trim();

        await CloseOpenAssignmentIfPresentAsync(asset, now, "Closed because the asset was retired.", cancellationToken)
            .ConfigureAwait(false);

        asset.Status = AssetStatus.Retired;
        asset.CurrentAssigneeUserId = null;
        asset.QuantityOnHand = InventoryRules.CanonicalQuantity(asset.IsSerialized, asset.QuantityOnHand, asset.Status);
        asset.UpdatedAt = now;

        await _persistence.UpdateAssetAsync(asset, cancellationToken).ConfigureAwait(false);
        await _lifecycle.RecordEventAsync(
            new AssetLifecycleEventData
            {
                AssetId = asset.Id,
                FromStatus = fromStatus.ToString(),
                ToStatus = AssetStatus.Retired.ToString(),
                Condition = asset.Condition.ToString(),
                OccurredAt = now,
                Reason = eventReason
            },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateStatusAsync(int assetId, string status, string? reason, CancellationToken cancellationToken = default)
    {
        var asset = await RequireAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        var nextStatus = InventoryRules.ParseStatus(status);
        var open = await _persistence.GetOpenAssignmentForAssetAsync(assetId, cancellationToken).ConfigureAwait(false);

        if (nextStatus == AssetStatus.Assigned && open is null)
        {
            throw new InvalidOperationException("Status Assigned requires an open assignment. Use IAssetAssignmentService.");
        }

        if (open is not null && nextStatus is AssetStatus.Available or AssetStatus.Reserved or AssetStatus.UnderMaintenance)
        {
            throw new InvalidOperationException("Return the open assignment before changing status away from Assigned.");
        }

        if (nextStatus == AssetStatus.Retired)
        {
            await RetireAsync(assetId, reason, cancellationToken).ConfigureAwait(false);
            return;
        }

        var fromStatus = asset.Status;
        var now = DateTime.UtcNow;
        if (nextStatus is AssetStatus.Lost)
        {
            await CloseOpenAssignmentIfPresentAsync(asset, now, "Closed because the asset was marked Lost.", cancellationToken)
                .ConfigureAwait(false);
            asset.CurrentAssigneeUserId = null;
        }

        asset.Status = nextStatus;
        asset.QuantityOnHand = InventoryRules.CanonicalQuantity(asset.IsSerialized, asset.QuantityOnHand, asset.Status);
        asset.UpdatedAt = now;

        await _persistence.UpdateAssetAsync(asset, cancellationToken).ConfigureAwait(false);
        await _lifecycle.RecordEventAsync(
            new AssetLifecycleEventData
            {
                AssetId = asset.Id,
                FromStatus = fromStatus.ToString(),
                ToStatus = asset.Status.ToString(),
                Condition = asset.Condition.ToString(),
                OccurredAt = now,
                Reason = string.IsNullOrWhiteSpace(reason) ? "Status updated." : reason.Trim()
            },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateConditionAsync(int assetId, string condition, string? reason, CancellationToken cancellationToken = default)
    {
        var asset = await RequireAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        var nextCondition = InventoryRules.ParseCondition(condition);
        var now = DateTime.UtcNow;
        asset.Condition = nextCondition;
        asset.UpdatedAt = now;

        await _persistence.UpdateAssetAsync(asset, cancellationToken).ConfigureAwait(false);
        await _lifecycle.RecordEventAsync(
            new AssetLifecycleEventData
            {
                AssetId = asset.Id,
                ToStatus = asset.Status.ToString(),
                Condition = asset.Condition.ToString(),
                OccurredAt = now,
                Reason = string.IsNullOrWhiteSpace(reason) ? "Condition updated." : reason.Trim()
            },
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<AssetAvailability> GetAvailabilityAsync(int? assetId, CancellationToken cancellationToken = default)
    {
        var assets = await _persistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        if (assetId is int id)
        {
            var asset = assets.FirstOrDefault(item => item.Id == id)
                ?? throw new InvalidOperationException($"Asset {id} was not found.");
            var issuable = InventoryRules.IsIssuable(asset);
            var quantity = InventoryRules.QuantityAvailable(asset);
            return new AssetAvailability
            {
                AssetId = asset.Id,
                IsAvailable = issuable,
                QuantityAvailable = quantity,
                Status = asset.Status.ToString(),
                Explanation = InventoryRules.AvailabilityExplanation(asset, issuable, quantity)
            };
        }

        var issuableAssets = assets.Where(InventoryRules.IsIssuable).ToList();
        var quantityAvailable = issuableAssets.Sum(InventoryRules.QuantityAvailable);
        return new AssetAvailability
        {
            AssetId = null,
            IsAvailable = issuableAssets.Count > 0,
            QuantityAvailable = quantityAvailable,
            Status = string.Empty,
            Explanation =
                $"{issuableAssets.Count} of {assets.Count} assets are issuable, totaling {quantityAvailable} available unit(s)."
        };
    }

    private static void ApplyWriteData(
        Asset asset,
        AssetWriteData data,
        AssetStatus status,
        AssetCondition condition,
        bool preserveAssignee)
    {
        var tag = InventoryRules.NormalizeRequired(data.AssetTag, nameof(data.AssetTag));
        var name = InventoryRules.NormalizeRequired(data.Name, nameof(data.Name));
        InventoryRules.ValidateWriteValues(data.QuantityOnHand, data.PurchaseDate, data.WarrantyEndDate, data.UnitCost);

        asset.AssetTag = tag;
        asset.Name = name;
        asset.Description = InventoryRules.NormalizeOptional(data.Description);
        asset.CategoryId = data.CategoryId;
        asset.IsSerialized = data.IsSerialized;
        asset.Status = status;
        asset.Condition = condition;
        asset.QuantityOnHand = InventoryRules.CanonicalQuantity(data.IsSerialized, data.QuantityOnHand, status);
        asset.Location = InventoryRules.NormalizeOptional(data.Location);
        asset.PurchaseDate = data.PurchaseDate;
        asset.WarrantyEndDate = data.WarrantyEndDate;
        asset.UnitCost = data.UnitCost;
        asset.IsSensitive = data.IsSensitive;
        if (!preserveAssignee)
        {
            asset.CurrentAssigneeUserId = null;
        }
    }

    private async Task EnsureUniqueTagAsync(string assetTag, int? exceptAssetId, CancellationToken cancellationToken)
    {
        var existing = await _persistence.GetAssetByTagAsync(assetTag, cancellationToken).ConfigureAwait(false);
        if (existing is not null && existing.Id != exceptAssetId)
        {
            throw new InvalidOperationException($"Asset tag '{assetTag}' is already in use.");
        }
    }

    private async Task<Asset> RequireAssetAsync(int assetId, CancellationToken cancellationToken)
    {
        return await _persistence.GetAssetByIdAsync(assetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {assetId} was not found.");
    }

    private async Task CloseOpenAssignmentIfPresentAsync(
        Asset asset,
        DateTime now,
        string notes,
        CancellationToken cancellationToken)
    {
        var open = await _persistence.GetOpenAssignmentForAssetAsync(asset.Id, cancellationToken).ConfigureAwait(false);
        if (open is null)
        {
            return;
        }

        open.ReturnedAt = now;
        open.Notes = string.IsNullOrWhiteSpace(open.Notes) ? notes : $"{open.Notes} {notes}";
        await _persistence.UpdateAssignmentAsync(open, cancellationToken).ConfigureAwait(false);
        asset.CurrentAssigneeUserId = null;
    }
}

internal static class InventoryRules
{
    public static string NormalizeRequired(string? value, string fieldName)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new ArgumentException($"{fieldName} is required.", fieldName);
        }

        return trimmed;
    }

    public static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    public static void ValidateWriteValues(
        int quantityOnHand,
        DateTime? purchaseDate,
        DateTime? warrantyEndDate,
        decimal? unitCost)
    {
        if (quantityOnHand < 0)
        {
            throw new ArgumentException("QuantityOnHand cannot be negative.", nameof(quantityOnHand));
        }

        if (purchaseDate is not null && warrantyEndDate is not null && warrantyEndDate.Value.Date < purchaseDate.Value.Date)
        {
            throw new ArgumentException("WarrantyEndDate cannot be before PurchaseDate.", nameof(warrantyEndDate));
        }

        if (unitCost is < 0)
        {
            throw new ArgumentException("UnitCost cannot be negative.", nameof(unitCost));
        }
    }

    public static int CanonicalQuantity(bool isSerialized, int quantityOnHand, AssetStatus status)
    {
        if (!isSerialized)
        {
            return quantityOnHand;
        }

        return status is AssetStatus.Retired or AssetStatus.Lost ? 0 : 1;
    }

    public static AssetStatus ParseStatus(string? status)
    {
        if (!TryParseStatus(status, out var parsed))
        {
            throw new ArgumentException(
                "Status must be one of: Available, Assigned, UnderMaintenance, Reserved, Retired, Lost.",
                nameof(status));
        }

        return parsed;
    }

    public static AssetCondition ParseCondition(string? condition)
    {
        if (!TryParseCondition(condition, out var parsed))
        {
            throw new ArgumentException(
                "Condition must be one of: Excellent, Good, Fair, Poor, Damaged.",
                nameof(condition));
        }

        return parsed;
    }

    public static bool TryParseStatus(string? status, out AssetStatus parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(status))
        {
            return false;
        }

        var value = status.Trim();
        return Enum.TryParse(value, ignoreCase: true, out parsed)
            && Enum.GetNames<AssetStatus>().Contains(value, StringComparer.OrdinalIgnoreCase);
    }

    public static bool TryParseCondition(string? condition, out AssetCondition parsed)
    {
        parsed = default;
        if (string.IsNullOrWhiteSpace(condition))
        {
            return false;
        }

        var value = condition.Trim();
        return Enum.TryParse(value, ignoreCase: true, out parsed)
            && Enum.GetNames<AssetCondition>().Contains(value, StringComparer.OrdinalIgnoreCase);
    }

    public static bool IsIssuable(Asset asset)
    {
        if (asset.Status != AssetStatus.Available)
        {
            return false;
        }

        return asset.IsSerialized || asset.QuantityOnHand > 0;
    }

    public static int QuantityAvailable(Asset asset)
    {
        if (!IsIssuable(asset))
        {
            return 0;
        }

        return asset.IsSerialized ? 1 : asset.QuantityOnHand;
    }

    public static string AvailabilityExplanation(Asset asset, bool issuable, int quantityAvailable)
    {
        if (issuable)
        {
            return asset.IsSerialized
                ? "Serialized asset status is Available and can be issued."
                : $"Non-serialized stock on hand is {asset.QuantityOnHand} and status is Available.";
        }

        if (asset.Status is AssetStatus.Retired or AssetStatus.Lost)
        {
            return $"Status is {asset.Status}; the asset remains in inventory history but cannot be issued.";
        }

        if (!asset.IsSerialized && asset.Status == AssetStatus.Available && asset.QuantityOnHand <= 0)
        {
            return "Status is Available but QuantityOnHand is 0.";
        }

        return $"Status is {asset.Status}; {quantityAvailable} unit(s) are available to issue.";
    }
}

internal static class InventoryMapping
{
    public static AssetSummary ToSummary(Asset asset)
    {
        return new AssetSummary
        {
            Id = asset.Id,
            AssetTag = asset.AssetTag,
            Name = asset.Name,
            Description = asset.Description,
            CategoryId = asset.CategoryId,
            Status = asset.Status.ToString(),
            Condition = asset.Condition.ToString(),
            IsSerialized = asset.IsSerialized,
            QuantityOnHand = asset.QuantityOnHand,
            CurrentAssigneeUserId = asset.CurrentAssigneeUserId,
            IsSensitive = asset.IsSensitive,
            Location = asset.Location,
            PurchaseDate = asset.PurchaseDate,
            WarrantyEndDate = asset.WarrantyEndDate,
            UnitCost = asset.UnitCost
        };
    }
}
