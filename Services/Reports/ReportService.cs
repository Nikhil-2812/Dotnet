using team_6_dotnet.Models.Assets;
using team_6_dotnet.Services.Assets;

namespace team_6_dotnet.Services.Reports;

public sealed class ReportService : IReportService
{
    private readonly IInventoryPersistence _persistence;

    public ReportService(IInventoryPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<InventorySummaryReport> GetInventorySummaryAsync(
        CancellationToken cancellationToken = default)
    {
        var assets = await _persistence
            .GetAssetsAsync(cancellationToken)
            .ConfigureAwait(false);

        return new InventorySummaryReport
        {
            TotalAssets = assets.Count,
            AvailableAssets = assets.Count(asset => asset.Status == AssetStatus.Available),
            AssignedAssets = assets.Count(asset => asset.Status == AssetStatus.Assigned),
            UnderMaintenanceAssets = assets.Count(
                asset => asset.Status == AssetStatus.UnderMaintenance),
            ReservedAssets = assets.Count(
                asset => asset.Status == AssetStatus.Reserved),
            RetiredAssets = assets.Count(
                asset => asset.Status == AssetStatus.Retired),
            LostAssets = assets.Count(
                asset => asset.Status == AssetStatus.Lost)
        };
    }

    public async Task<IReadOnlyList<AssetReportRow>> GetAssetInventoryReportAsync(
        CancellationToken cancellationToken = default)
    {
        var assets = await _persistence
            .GetAssetsAsync(cancellationToken)
            .ConfigureAwait(false);

        return assets
            .OrderBy(asset => asset.Id)
            .Select(asset => new AssetReportRow
            {
                Id = asset.Id,
                AssetTag = asset.AssetTag,
                Name = asset.Name,
                CategoryId = asset.CategoryId,
                Status = asset.Status.ToString(),
                Condition = asset.Condition.ToString(),
                IsSerialized = asset.IsSerialized,
                QuantityOnHand = asset.QuantityOnHand,
                CurrentAssigneeUserId = asset.CurrentAssigneeUserId,
                Location = asset.Location,
                CreatedAt = asset.CreatedAt
            })
            .ToList();
    }

    public async Task<IReadOnlyList<StatusReportRow>> GetStatusReportAsync(
        CancellationToken cancellationToken = default)
    {
        var assets = await _persistence
            .GetAssetsAsync(cancellationToken)
            .ConfigureAwait(false);

        var counts = assets
            .GroupBy(asset => asset.Status)
            .ToDictionary(
                group => group.Key,
                group => group.Count());

        return Enum.GetValues<AssetStatus>()
            .Select(status => new StatusReportRow
            {
                Status = status.ToString(),
                Count = counts.GetValueOrDefault(status)
            })
            .ToList();
    }

    public async Task<IReadOnlyList<LocationReportRow>> GetLocationReportAsync(
        CancellationToken cancellationToken = default)
    {
        var assets = await _persistence
            .GetAssetsAsync(cancellationToken)
            .ConfigureAwait(false);

        return assets
            .GroupBy(asset => asset.Location)
            .OrderBy(group => group.Key is null)
            .ThenBy(
                group => group.Key,
                StringComparer.OrdinalIgnoreCase)
            .Select(group => new LocationReportRow
            {
                Location = group.Key,
                Count = group.Count()
            })
            .ToList();
    }

    public async Task<IReadOnlyList<MonthlyAssetAdditionReportRow>>
        GetMonthlyAssetAdditionReportAsync(
            CancellationToken cancellationToken = default)
    {
        var assets = await _persistence
            .GetAssetsAsync(cancellationToken)
            .ConfigureAwait(false);

        return assets
            .GroupBy(asset => new
            {
                asset.CreatedAt.Year,
                asset.CreatedAt.Month
            })
            .OrderBy(group => group.Key.Year)
            .ThenBy(group => group.Key.Month)
            .Select(group => new MonthlyAssetAdditionReportRow
            {
                Year = group.Key.Year,
                Month = group.Key.Month,
                Count = group.Count()
            })
            .ToList();
    }
}