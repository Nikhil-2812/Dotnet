namespace team_6_dotnet.ViewModels;

/// <summary>
/// Asset details including assignment, lifecycle, availability, and rule-based risk.
/// Does not embed User, Category, AuditLog, or Notification types.
/// </summary>
public class AssetDetailsViewModel
{
    public int Id { get; set; }

    public string AssetTag { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Condition { get; set; } = string.Empty;

    public bool IsSerialized { get; set; }

    public int QuantityOnHand { get; set; }

    public string? Location { get; set; }

    public DateTime? PurchaseDate { get; set; }

    public DateTime? WarrantyEndDate { get; set; }

    public decimal? UnitCost { get; set; }

    public bool IsSensitive { get; set; }

    public int? CurrentAssigneeUserId { get; set; }

    public InventoryAvailabilityViewModel Availability { get; set; } = new();

    public string? RiskLevel { get; set; }

    public string? RiskReason { get; set; }

    public SmartAssetIndicatorViewModel SmartIndicator { get; set; } = new();

    public IList<AssetAssignmentViewModel> AssignmentHistory { get; set; } = new List<AssetAssignmentViewModel>();

    public IList<AssetLifecycleEventViewModel> LifecycleHistory { get; set; } = new List<AssetLifecycleEventViewModel>();

    public IList<AssetMaintenanceViewModel> MaintenanceHistory { get; set; } = new List<AssetMaintenanceViewModel>();
}

public class AssetMaintenanceViewModel
{
    public DateTime ScheduledDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? AssignedTo { get; set; }

    public decimal? Cost { get; set; }

    public string? Notes { get; set; }
}

/// <summary>
/// Lifecycle row for the details timeline. Inventory-owned UI shape only.
/// </summary>
public class AssetLifecycleEventViewModel
{
    public int Id { get; set; }

    public string? FromStatus { get; set; }

    public string? ToStatus { get; set; }

    public string? Condition { get; set; }

    public int? ActorUserId { get; set; }

    public DateTime OccurredAt { get; set; }

    public string Reason { get; set; } = string.Empty;
}

public class SmartAssetIndicatorViewModel
{
    public bool IsDue { get; set; }

    public bool IsOverdue { get; set; }

    public bool RecentlyMaintained { get; set; }

    public bool UnderMaintenance { get; set; }

    public string Label { get; set; } = string.Empty;

    public string Summary { get; set; } = string.Empty;
}
