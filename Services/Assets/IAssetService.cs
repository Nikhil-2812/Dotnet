namespace team_6_dotnet.Services.Assets;

/// <summary>
/// Inventory-owned contract for asset queries and lifecycle-safe mutations.
/// Implementations must not assume User, Category, Audit, Notification, or DbContext types yet.
/// Related records are identified by primitive IDs so owning modules can be wired later.
/// </summary>
public interface IAssetService
{
    /// <summary>
    /// Returns assets for inventory screens. Does not load User or Category entities.
    /// </summary>
    Task<IReadOnlyList<AssetSummary>> GetAssetsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single asset by identifier, or null if it does not exist.
    /// </summary>
    Task<AssetSummary?> GetAssetByIdAsync(int assetId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Free-text search across inventory-owned fields such as tag and name.
    /// </summary>
    Task<IReadOnlyList<AssetSummary>> SearchAsync(string? query, CancellationToken cancellationToken = default);

    /// <summary>
    /// Filters assets using primitive criteria. Category and assignee are IDs only.
    /// </summary>
    Task<IReadOnlyList<AssetSummary>> FilterAsync(AssetFilterCriteria criteria, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates an asset from inventory form data. Category is stored as an ID, not a Category entity.
    /// </summary>
    Task<int> CreateAsync(AssetWriteData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing asset. Does not change assignment; use <see cref="IAssetAssignmentService"/>.
    /// </summary>
    Task UpdateAsync(int assetId, AssetWriteData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retires/decommissions an asset (soft end-of-life). History must be preserved by a later implementation.
    /// </summary>
    Task RetireAsync(int assetId, string? reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates inventory status using a documented string value, not a Role or User type.
    /// Intended values: Available, Assigned, UnderMaintenance, Reserved, Retired, Lost.
    /// </summary>
    Task UpdateStatusAsync(int assetId, string status, string? reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates physical condition using a documented string value.
    /// Intended values: Excellent, Good, Fair, Poor, Damaged.
    /// </summary>
    Task UpdateConditionAsync(int assetId, string condition, string? reason, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns availability for one asset or, when <paramref name="assetId"/> is null, an inventory snapshot.
    /// </summary>
    Task<AssetAvailability> GetAvailabilityAsync(int? assetId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Read model used by asset contracts. No navigation to User or Category classes.
/// </summary>
public sealed class AssetSummary
{
    public int Id { get; init; }

    public string AssetTag { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    /// <summary>Foreign key only. Category entity belongs to the Categories module.</summary>
    public int? CategoryId { get; init; }

    /// <summary>Available, Assigned, UnderMaintenance, Reserved, Retired, Lost.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>Excellent, Good, Fair, Poor, Damaged.</summary>
    public string Condition { get; init; } = string.Empty;

    public bool IsSerialized { get; init; }

    public int QuantityOnHand { get; init; }

    /// <summary>Foreign key only. User entity belongs to the Users module.</summary>
    public int? CurrentAssigneeUserId { get; init; }

    public bool IsSensitive { get; init; }

    public string? Location { get; init; }

    public DateTime? PurchaseDate { get; init; }

    public DateTime? WarrantyEndDate { get; init; }

    public decimal? UnitCost { get; init; }
}

/// <summary>
/// Primitive filter input. Unknown modules are referenced by ID, never by type.
/// </summary>
public sealed class AssetFilterCriteria
{
    public string? Query { get; init; }

    public int? CategoryId { get; init; }

    public string? Status { get; init; }

    public string? Condition { get; init; }

    public int? AssigneeUserId { get; init; }

    public bool? LowStockOnly { get; init; }

    public bool? AvailableOnly { get; init; }
}

/// <summary>
/// Inventory write payload matching asset create/edit forms.
/// </summary>
public sealed class AssetWriteData
{
    public string AssetTag { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public int? CategoryId { get; init; }

    public bool IsSerialized { get; init; }

    public int QuantityOnHand { get; init; }

    public string Status { get; init; } = "Available";

    public string Condition { get; init; } = "Good";

    public string? Location { get; init; }

    public DateTime? PurchaseDate { get; init; }

    public DateTime? WarrantyEndDate { get; init; }

    public decimal? UnitCost { get; init; }

    public bool IsSensitive { get; init; }
}

/// <summary>
/// Availability result for a single asset or an aggregated snapshot.
/// </summary>
public sealed class AssetAvailability
{
    public int? AssetId { get; init; }

    public bool IsAvailable { get; init; }

    public int QuantityAvailable { get; init; }

    public string Status { get; init; } = string.Empty;

    public string Explanation { get; init; } = string.Empty;
}
