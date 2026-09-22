namespace team_6_dotnet.Services.Assets;

/// <summary>
/// Inventory-owned contract for asset lifecycle history.
/// Events are recorded as inventory data; AuditLog remains owned by the Audit module.
/// </summary>
public interface IAssetLifecycleService
{
    /// <summary>
    /// Appends a lifecycle event. Actor is a user ID, not a User type.
    /// </summary>
    Task RecordEventAsync(AssetLifecycleEventData eventData, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns chronological lifecycle history for an asset.
    /// </summary>
    Task<IReadOnlyList<AssetLifecycleEventData>> GetHistoryAsync(int assetId, CancellationToken cancellationToken = default);
}

/// <summary>
/// One lifecycle transition or note. Status and condition are documented strings.
/// </summary>
public sealed class AssetLifecycleEventData
{
    public int? Id { get; init; }

    public int AssetId { get; init; }

    /// <summary>Previous status, if this event is a status change.</summary>
    public string? FromStatus { get; init; }

    /// <summary>New status, if this event is a status change.</summary>
    public string? ToStatus { get; init; }

    public string? Condition { get; init; }

    /// <summary>User ID of the actor. Users module owns the User entity.</summary>
    public int? ActorUserId { get; init; }

    public DateTime OccurredAt { get; init; }

    public string Reason { get; init; } = string.Empty;
}
