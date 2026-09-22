using team_6_dotnet.Models.Assets;

namespace team_6_dotnet.Services.Assets;

/// <summary>
/// Append-only inventory lifecycle history. There are no update or delete operations.
/// </summary>
public sealed class AssetLifecycleService : IAssetLifecycleService
{
    private readonly IInventoryPersistence _persistence;

    public AssetLifecycleService(IInventoryPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task RecordEventAsync(AssetLifecycleEventData eventData, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        var asset = await _persistence.GetAssetByIdAsync(eventData.AssetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {eventData.AssetId} was not found.");

        var reason = InventoryRules.NormalizeRequired(eventData.Reason, nameof(eventData.Reason));
        AssetStatus? fromStatus = null;
        AssetStatus? toStatus = null;
        AssetCondition? condition = null;

        if (eventData.FromStatus is not null)
        {
            fromStatus = InventoryRules.ParseStatus(eventData.FromStatus);
        }

        if (eventData.ToStatus is not null)
        {
            toStatus = InventoryRules.ParseStatus(eventData.ToStatus);
        }

        if (eventData.Condition is not null)
        {
            condition = InventoryRules.ParseCondition(eventData.Condition);
        }

        var occurredAt = eventData.OccurredAt == default ? DateTime.UtcNow : eventData.OccurredAt;
        var lifecycleEvent = new AssetLifecycleEvent
        {
            AssetId = asset.Id,
            FromStatus = fromStatus,
            ToStatus = toStatus,
            Condition = condition,
            ActorUserId = eventData.ActorUserId,
            OccurredAt = occurredAt,
            Reason = reason
        };

        await _persistence.AppendLifecycleEventAsync(lifecycleEvent, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AssetLifecycleEventData>> GetHistoryAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        var asset = await _persistence.GetAssetByIdAsync(assetId, cancellationToken).ConfigureAwait(false);
        if (asset is null)
        {
            throw new InvalidOperationException($"Asset {assetId} was not found.");
        }

        var events = await _persistence.GetLifecycleEventsForAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        return events
            .OrderBy(item => item.OccurredAt)
            .ThenBy(item => item.Id)
            .Select(item => new AssetLifecycleEventData
            {
                Id = item.Id,
                AssetId = item.AssetId,
                FromStatus = item.FromStatus?.ToString(),
                ToStatus = item.ToStatus?.ToString(),
                Condition = item.Condition?.ToString(),
                ActorUserId = item.ActorUserId,
                OccurredAt = item.OccurredAt,
                Reason = item.Reason
            })
            .ToList();
    }
}
