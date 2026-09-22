namespace team_6_dotnet.Services.Assets;

/// <summary>
/// Inventory-owned contract for assigning and returning assets.
/// Assignees are identified by user ID only until the Users module is available.
/// </summary>
public interface IAssetAssignmentService
{
    /// <summary>
    /// Assigns an asset to a user ID. Does not load a User entity.
    /// </summary>
    Task AssignAsync(AssetAssignmentRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Records return of the current (or specified) assignment and restores inventory availability.
    /// </summary>
    Task ReturnAsync(int assetId, int? assignmentId, string? notes, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns assignment history for an asset, using user IDs rather than User types.
    /// </summary>
    Task<IReadOnlyList<AssetAssignmentRecord>> GetAssignmentHistoryAsync(int assetId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Input for assigning an asset. Actor and assignee are primitive user IDs.
/// </summary>
public sealed class AssetAssignmentRequest
{
    public int AssetId { get; init; }

    /// <summary>User ID from the Users module (not yet present).</summary>
    public int AssigneeUserId { get; init; }

    /// <summary>User ID of the inventory actor performing the assignment.</summary>
    public int AssignedByUserId { get; init; }

    public DateTime? DueAt { get; init; }

    public string? Notes { get; init; }
}

/// <summary>
/// Historical assignment row for UI and later audit correlation by ID.
/// </summary>
public sealed class AssetAssignmentRecord
{
    public int Id { get; init; }

    public int AssetId { get; init; }

    public int AssigneeUserId { get; init; }

    public int AssignedByUserId { get; init; }

    public DateTime AssignedAt { get; init; }

    public DateTime? ReturnedAt { get; init; }

    public DateTime? DueAt { get; init; }

    public string? Notes { get; init; }
}
