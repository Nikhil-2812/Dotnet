using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Services.Dashboard;

/// <summary>
/// Read-only aggregation contract for Dashboard &amp; Analytics.
/// Does not own inventory entities and does not mutate assets.
/// </summary>
public interface IDashboardService
{
    /// <summary>
    /// Builds dashboard totals and groupings from inventory-owned asset data.
    /// </summary>
    Task<DashboardViewModel> GetDashboardAsync(CancellationToken cancellationToken = default);
}
