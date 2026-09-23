using team_6_dotnet.Models.Assets;
using team_6_dotnet.Services.Assets;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Services.Dashboard;

/// <summary>
/// Read-only dashboard aggregations over <see cref="IInventoryPersistence"/>.
/// Uses the persistence port so monthly totals can read <see cref="Asset.CreatedAt"/>,
/// which is not present on <c>AssetSummary</c>.
/// </summary>
public sealed class DashboardService : IDashboardService
{
    private readonly IInventoryPersistence _persistence;

    public DashboardService(IInventoryPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<DashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var assets = await _persistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false)
            ?? Array.Empty<Asset>();

        // TODO: Recent Activity cannot be produced yet. IAssetLifecycleService and
        // IInventoryPersistence only expose GetHistoryAsync / GetLifecycleEventsForAssetAsync
        // per asset. There is no global lifecycle feed. Do not N+1 query every asset,
        // and do not change inventory contracts from this module.

        return new DashboardViewModel
        {
            TotalAssets = assets.Count,
            AvailableAssets = assets.Count(asset => asset.Status == AssetStatus.Available),
            AssignedAssets = assets.Count(asset => asset.Status == AssetStatus.Assigned),
            AssetsByStatus = CountByStatus(assets),
            AssetsByCategoryId = CountByCategoryId(assets),
            AssetsByLocation = CountByLocation(assets),
            MonthlyAssetAdditions = CountMonthlyAdditions(assets)
        };
    }

    private static IList<DashboardStatusCountViewModel> CountByStatus(IReadOnlyList<Asset> assets)
    {
        var counts = assets
            .GroupBy(asset => asset.Status)
            .ToDictionary(group => group.Key, group => group.Count());

        return Enum.GetValues<AssetStatus>()
            .Select(status => new DashboardStatusCountViewModel
            {
                Status = status.ToString(),
                Count = counts.GetValueOrDefault(status)
            })
            .ToList();
    }

    private static IList<DashboardCategoryCountViewModel> CountByCategoryId(IReadOnlyList<Asset> assets)
    {
        if (assets.Count == 0)
        {
            return new List<DashboardCategoryCountViewModel>();
        }

        return assets
            .GroupBy(asset => asset.CategoryId)
            .OrderBy(group => group.Key.HasValue)
            .ThenBy(group => group.Key)
            .Select(group => new DashboardCategoryCountViewModel
            {
                CategoryId = group.Key,
                Count = group.Count()
            })
            .ToList();
    }

    private static IList<DashboardLocationCountViewModel> CountByLocation(IReadOnlyList<Asset> assets)
    {
        if (assets.Count == 0)
        {
            return new List<DashboardLocationCountViewModel>();
        }

        return assets
            .GroupBy(asset => asset.Location)
            .OrderBy(group => group.Key is null)
            .ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => new DashboardLocationCountViewModel
            {
                Location = group.Key,
                Count = group.Count()
            })
            .ToList();
    }

    private static IList<DashboardMonthlyAdditionViewModel> CountMonthlyAdditions(IReadOnlyList<Asset> assets)
    {
        if (assets.Count == 0)
        {
            return new List<DashboardMonthlyAdditionViewModel>();
        }

        return assets
            .GroupBy(asset => new { asset.CreatedAt.Year, asset.CreatedAt.Month })
            .OrderBy(group => group.Key.Year)
            .ThenBy(group => group.Key.Month)
            .Select(group => new DashboardMonthlyAdditionViewModel
            {
                Year = group.Key.Year,
                Month = group.Key.Month,
                Count = group.Count()
            })
            .ToList();
    }
}
