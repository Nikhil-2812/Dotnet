using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Dashboard;

namespace team_6_dotnet.Controllers;

public sealed class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        ArgumentNullException.ThrowIfNull(dashboardService);
        _dashboardService = dashboardService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var model = await _dashboardService.GetDashboardAsync(cancellationToken).ConfigureAwait(false);
        return View(model);
    }
}
