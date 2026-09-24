using team_6_dotnet.Services.Reports;

namespace team_6_dotnet.ViewModels;

public class ReportsIndexViewModel
{
    public InventorySummaryReport Summary { get; set; } = new();

    public IReadOnlyList<AssetReportRow> Assets { get; set; } = Array.Empty<AssetReportRow>();

    public IReadOnlyList<StatusReportRow> StatusRows { get; set; } = Array.Empty<StatusReportRow>();

    public IReadOnlyList<LocationReportRow> LocationRows { get; set; } = Array.Empty<LocationReportRow>();

    public IReadOnlyList<MonthlyAssetAdditionReportRow> MonthlyAdditions { get; set; } =
        Array.Empty<MonthlyAssetAdditionReportRow>();
}
