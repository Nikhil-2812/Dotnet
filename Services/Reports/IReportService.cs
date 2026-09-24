namespace team_6_dotnet.Services.Reports;

public interface IReportService
{
    Task<InventorySummaryReport> GetInventorySummaryAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssetReportRow>> GetAssetInventoryReportAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatusReportRow>> GetStatusReportAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LocationReportRow>> GetLocationReportAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MonthlyAssetAdditionReportRow>> GetMonthlyAssetAdditionReportAsync(
        CancellationToken cancellationToken = default);
}

public sealed class InventorySummaryReport
{
    public int TotalAssets { get; init; }
    public int AvailableAssets { get; init; }
    public int AssignedAssets { get; init; }
    public int UnderMaintenanceAssets { get; init; }
    public int ReservedAssets { get; init; }
    public int RetiredAssets { get; init; }
    public int LostAssets { get; init; }
}

public sealed class AssetReportRow
{
    public int Id { get; init; }
    public string AssetTag { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int? CategoryId { get; init; }
    public string Status { get; init; } = string.Empty;
    public string Condition { get; init; } = string.Empty;
    public bool IsSerialized { get; init; }
    public int QuantityOnHand { get; init; }
    public int? CurrentAssigneeUserId { get; init; }
    public string? Location { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class StatusReportRow
{
    public string Status { get; init; } = string.Empty;
    public int Count { get; init; }
}

public sealed class LocationReportRow
{
    public string? Location { get; init; }
    public int Count { get; init; }
}

public sealed class MonthlyAssetAdditionReportRow
{
    public int Year { get; init; }
    public int Month { get; init; }
    public int Count { get; init; }
}