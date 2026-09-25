namespace team_6_dotnet.Services.Maintenance;

public interface IMaintenanceService
{
    Task<IReadOnlyList<MaintenanceSummary>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaintenanceSummary>> GetForAssetAsync(int assetId, CancellationToken cancellationToken = default);

    Task<MaintenanceSummary?> GetByIdAsync(int maintenanceId, CancellationToken cancellationToken = default);

    Task<int> CreateAsync(MaintenanceWriteData data, CancellationToken cancellationToken = default);

    Task UpdateAsync(int maintenanceId, MaintenanceWriteData data, CancellationToken cancellationToken = default);

    Task CompleteAsync(int maintenanceId, string? notes, CancellationToken cancellationToken = default);

    Task DeleteAsync(int maintenanceId, CancellationToken cancellationToken = default);

    Task<SmartAssetIndicator> GetSmartIndicatorAsync(int assetId, CancellationToken cancellationToken = default);
}

public sealed class MaintenanceWriteData
{
    public int AssetId { get; init; }

    public DateTime ScheduledDate { get; init; }

    public DateTime? CompletedDate { get; init; }

    public string Status { get; init; } = "Scheduled";

    public string Description { get; init; } = string.Empty;

    public string? AssignedTo { get; init; }

    public decimal? Cost { get; init; }

    public string? Notes { get; init; }
}

public sealed class MaintenanceSummary
{
    public int Id { get; init; }

    public int AssetId { get; init; }

    public string AssetName { get; init; } = string.Empty;

    public string AssetTag { get; init; } = string.Empty;

    public DateTime ScheduledDate { get; init; }

    public DateTime? CompletedDate { get; init; }

    public string Status { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string? AssignedTo { get; init; }

    public decimal? Cost { get; init; }

    public string? Notes { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}

public sealed class SmartAssetIndicator
{
    public bool IsDue { get; init; }

    public bool IsOverdue { get; init; }

    public bool RecentlyMaintained { get; init; }

    public bool UnderMaintenance { get; init; }

    public string Label { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;
}
