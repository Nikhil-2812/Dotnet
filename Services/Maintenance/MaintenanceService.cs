using team_6_dotnet.Models.Assets;
using team_6_dotnet.Models.Maintenance;
using team_6_dotnet.Services.Assets;

namespace team_6_dotnet.Services.Maintenance;

public sealed class MaintenanceService : IMaintenanceService
{
    private readonly IMaintenancePersistence _persistence;
    private readonly IInventoryPersistence _inventoryPersistence;

    public MaintenanceService(IMaintenancePersistence persistence, IInventoryPersistence inventoryPersistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        ArgumentNullException.ThrowIfNull(inventoryPersistence);
        _persistence = persistence;
        _inventoryPersistence = inventoryPersistence;
    }

    public async Task<IReadOnlyList<MaintenanceSummary>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var records = await _persistence.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return await MaterializeAsync(records, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<MaintenanceSummary>> GetForAssetAsync(int assetId, CancellationToken cancellationToken = default)
    {
        var asset = await _inventoryPersistence.GetAssetByIdAsync(assetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {assetId} was not found.");

        var records = await _persistence.GetForAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        return await MaterializeAsync(records, cancellationToken).ConfigureAwait(false);
    }

    public async Task<MaintenanceSummary?> GetByIdAsync(int maintenanceId, CancellationToken cancellationToken = default)
    {
        var record = await _persistence.GetByIdAsync(maintenanceId, cancellationToken).ConfigureAwait(false);
        if (record is null)
        {
            return null;
        }

        return (await MaterializeAsync(new[] { record }, cancellationToken).ConfigureAwait(false)).FirstOrDefault();
    }

    public async Task<int> CreateAsync(MaintenanceWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.AssetId <= 0)
        {
            throw new ArgumentException("Asset ID must be positive.", nameof(data.AssetId));
        }

        var asset = await _inventoryPersistence.GetAssetByIdAsync(data.AssetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {data.AssetId} was not found.");

        var scheduledDate = data.ScheduledDate == default ? DateTime.UtcNow : data.ScheduledDate;
        var status = ParseStatus(data.Status);
        var record = new MaintenanceRecord
        {
            AssetId = asset.Id,
            ScheduledDate = scheduledDate,
            CompletedDate = data.CompletedDate,
            Status = status,
            Description = NormalizeText(data.Description, nameof(data.Description)),
            AssignedTo = string.IsNullOrWhiteSpace(data.AssignedTo) ? null : data.AssignedTo.Trim(),
            Cost = data.Cost,
            Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        if (status == MaintenanceStatus.Completed && record.CompletedDate is null)
        {
            record.CompletedDate = DateTime.UtcNow;
        }

        return await _persistence.AddAsync(record, cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateAsync(int maintenanceId, MaintenanceWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var record = await _persistence.GetByIdAsync(maintenanceId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Maintenance record {maintenanceId} was not found.");

        record.AssetId = data.AssetId;
        record.ScheduledDate = data.ScheduledDate == default ? record.ScheduledDate : data.ScheduledDate;
        record.CompletedDate = data.CompletedDate;
        record.Status = ParseStatus(data.Status);
        record.Description = NormalizeText(data.Description, nameof(data.Description));
        record.AssignedTo = string.IsNullOrWhiteSpace(data.AssignedTo) ? null : data.AssignedTo.Trim();
        record.Cost = data.Cost;
        record.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
        record.UpdatedAt = DateTime.UtcNow;

        if (record.Status == MaintenanceStatus.Completed && record.CompletedDate is null)
        {
            record.CompletedDate = DateTime.UtcNow;
        }

        await _persistence.UpdateAsync(record, cancellationToken).ConfigureAwait(false);
    }

    public async Task CompleteAsync(int maintenanceId, string? notes, CancellationToken cancellationToken = default)
    {
        var record = await _persistence.GetByIdAsync(maintenanceId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Maintenance record {maintenanceId} was not found.");

        record.Status = MaintenanceStatus.Completed;
        record.CompletedDate ??= DateTime.UtcNow;
        record.Notes = string.IsNullOrWhiteSpace(notes) ? record.Notes : notes.Trim();
        record.UpdatedAt = DateTime.UtcNow;

        await _persistence.UpdateAsync(record, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int maintenanceId, CancellationToken cancellationToken = default)
    {
        var record = await _persistence.GetByIdAsync(maintenanceId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Maintenance record {maintenanceId} was not found.");

        await _persistence.DeleteAsync(record.Id, cancellationToken).ConfigureAwait(false);
    }

    public async Task<SmartAssetIndicator> GetSmartIndicatorAsync(int assetId, CancellationToken cancellationToken = default)
    {
        var asset = await _inventoryPersistence.GetAssetByIdAsync(assetId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Asset {assetId} was not found.");

        var maintenanceRecords = await _persistence.GetForAssetAsync(assetId, cancellationToken).ConfigureAwait(false);
        var open = maintenanceRecords.FirstOrDefault(record => record.Status != MaintenanceStatus.Completed && record.Status != MaintenanceStatus.Cancelled);
        var lastCompleted = maintenanceRecords
            .Where(record => record.Status == MaintenanceStatus.Completed && record.CompletedDate is not null)
            .OrderByDescending(record => record.CompletedDate)
            .FirstOrDefault();

        var now = DateTime.UtcNow;
        var due = open is not null && open.ScheduledDate <= now;
        var overdue = open is not null && open.ScheduledDate < now.AddDays(-1);
        var recentlyMaintained = lastCompleted is not null && lastCompleted.CompletedDate >= now.AddDays(-30);
        var underMaintenance = asset.Status == AssetStatus.UnderMaintenance || open is not null && open.Status == MaintenanceStatus.InProgress;

        var label = underMaintenance ? "Under Maintenance" : overdue ? "Maintenance Overdue" : due ? "Maintenance Due" : recentlyMaintained ? "Recently Maintained" : "Healthy";
        var summary = underMaintenance
            ? "Asset is currently scheduled or in progress for maintenance."
            : overdue
                ? "Maintenance is overdue and should be reviewed promptly."
                : due
                    ? "Maintenance is due soon and should be scheduled."
                    : recentlyMaintained
                        ? "Recent maintenance indicates the asset is in good service condition."
                        : "No immediate maintenance action required.";

        return new SmartAssetIndicator
        {
            IsDue = due,
            IsOverdue = overdue,
            RecentlyMaintained = recentlyMaintained,
            UnderMaintenance = underMaintenance,
            Label = label,
            Summary = summary
        };
    }

    private async Task<IReadOnlyList<MaintenanceSummary>> MaterializeAsync(IEnumerable<MaintenanceRecord> records, CancellationToken cancellationToken)
    {
        var result = new List<MaintenanceSummary>();
        foreach (var record in records.OrderByDescending(item => item.ScheduledDate))
        {
            var asset = await _inventoryPersistence.GetAssetByIdAsync(record.AssetId, cancellationToken).ConfigureAwait(false);
            result.Add(new MaintenanceSummary
            {
                Id = record.Id,
                AssetId = record.AssetId,
                AssetName = asset?.Name ?? "Unknown asset",
                AssetTag = asset?.AssetTag ?? string.Empty,
                ScheduledDate = record.ScheduledDate,
                CompletedDate = record.CompletedDate,
                Status = record.Status.ToString(),
                Description = record.Description,
                AssignedTo = record.AssignedTo,
                Cost = record.Cost,
                Notes = record.Notes,
                CreatedAt = record.CreatedAt,
                UpdatedAt = record.UpdatedAt
            });
        }

        return result;
    }

    private static MaintenanceStatus ParseStatus(string status)
    {
        var value = (status ?? string.Empty).Trim();
        return value switch
        {
            "Scheduled" => MaintenanceStatus.Scheduled,
            "In Progress" => MaintenanceStatus.InProgress,
            "InProgress" => MaintenanceStatus.InProgress,
            "Completed" => MaintenanceStatus.Completed,
            "Cancelled" => MaintenanceStatus.Cancelled,
            _ => throw new ArgumentException("Status must be one of Scheduled, In Progress, Completed, or Cancelled.", nameof(status))
        };
    }

    private static string NormalizeText(string value, string fieldName)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            throw new ArgumentException($"{fieldName} is required.", fieldName);
        }

        return normalized;
    }
}
