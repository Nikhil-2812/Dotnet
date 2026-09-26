using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Reports;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize(Policy = PermissionCodes.ReportView)]
public sealed class ReportsController : Controller
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        ArgumentNullException.ThrowIfNull(reportService);
        _reportService = reportService;
    }

    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var summaryTask = _reportService.GetInventorySummaryAsync(cancellationToken);
        var assetsTask = _reportService.GetAssetInventoryReportAsync(cancellationToken);
        var statusTask = _reportService.GetStatusReportAsync(cancellationToken);
        var locationTask = _reportService.GetLocationReportAsync(cancellationToken);
        var monthlyTask = _reportService.GetMonthlyAssetAdditionReportAsync(cancellationToken);

        await Task.WhenAll(summaryTask, assetsTask, statusTask, locationTask, monthlyTask)
            .ConfigureAwait(false);

        var model = new ReportsIndexViewModel
        {
            Summary = await summaryTask.ConfigureAwait(false),
            Assets = await assetsTask.ConfigureAwait(false),
            StatusRows = await statusTask.ConfigureAwait(false),
            LocationRows = await locationTask.ConfigureAwait(false),
            MonthlyAdditions = await monthlyTask.ConfigureAwait(false)
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ExportAssetInventory(CancellationToken cancellationToken = default)
    {
        var rows = await _reportService.GetAssetInventoryReportAsync(cancellationToken).ConfigureAwait(false);
        var csv = BuildAssetInventoryCsv(rows);
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv", "asset-inventory.csv");
    }

    private static string BuildAssetInventoryCsv(IReadOnlyList<AssetReportRow> rows)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "Id,AssetTag,Name,CategoryId,Status,Condition,IsSerialized,QuantityOnHand,CurrentAssigneeUserId,Location,CreatedAt");

        foreach (var row in rows)
        {
            builder.Append(row.Id);
            builder.Append(',');
            builder.Append(Csv(row.AssetTag));
            builder.Append(',');
            builder.Append(Csv(row.Name));
            builder.Append(',');
            builder.Append(row.CategoryId?.ToString() ?? string.Empty);
            builder.Append(',');
            builder.Append(Csv(row.Status));
            builder.Append(',');
            builder.Append(Csv(row.Condition));
            builder.Append(',');
            builder.Append(row.IsSerialized);
            builder.Append(',');
            builder.Append(row.QuantityOnHand);
            builder.Append(',');
            builder.Append(row.CurrentAssigneeUserId?.ToString() ?? string.Empty);
            builder.Append(',');
            builder.Append(Csv(row.Location));
            builder.Append(',');
            builder.Append(Csv(row.CreatedAt.ToString("u")));
            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static string Csv(string? value)
    {
        var text = value ?? string.Empty;
        if (text.Contains('"') || text.Contains(',') || text.Contains('\n') || text.Contains('\r'))
        {
            return $"\"{text.Replace("\"", "\"\"")}\"";
        }

        return text;
    }
}
