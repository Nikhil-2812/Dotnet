using team_6_dotnet.Models.Maintenance;
using team_6_dotnet.Services.Maintenance;

namespace team_6_dotnet.Data;

public sealed class InMemoryMaintenancePersistence : IMaintenancePersistence
{
    private readonly object _gate = new();
    private readonly List<MaintenanceRecord> _records = new();
    private int _nextId = 1;

    public Task<IReadOnlyList<MaintenanceRecord>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<MaintenanceRecord>>(_records.ToList());
        }
    }

    public Task<IReadOnlyList<MaintenanceRecord>> GetForAssetAsync(int assetId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<MaintenanceRecord>>(
                _records.Where(record => record.AssetId == assetId).OrderByDescending(record => record.ScheduledDate).ToList());
        }
    }

    public Task<MaintenanceRecord?> GetByIdAsync(int maintenanceId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_records.FirstOrDefault(record => record.Id == maintenanceId));
        }
    }

    public Task<int> AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(maintenanceRecord);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            maintenanceRecord.Id = _nextId++;
            maintenanceRecord.CreatedAt = maintenanceRecord.CreatedAt == default ? DateTime.UtcNow : maintenanceRecord.CreatedAt;
            maintenanceRecord.UpdatedAt = maintenanceRecord.UpdatedAt == default ? maintenanceRecord.CreatedAt : maintenanceRecord.UpdatedAt;
            _records.Add(maintenanceRecord);
            return Task.FromResult(maintenanceRecord.Id);
        }
    }

    public Task UpdateAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(maintenanceRecord);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            var index = _records.FindIndex(record => record.Id == maintenanceRecord.Id);
            if (index >= 0)
            {
                maintenanceRecord.UpdatedAt = DateTime.UtcNow;
                _records[index] = maintenanceRecord;
            }

            return Task.CompletedTask;
        }
    }

    public Task DeleteAsync(int maintenanceId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _records.RemoveAll(record => record.Id == maintenanceId);
            return Task.CompletedTask;
        }
    }
}
