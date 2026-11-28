using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Models.Maintenance;
using team_6_dotnet.Services.Maintenance;

namespace team_6_dotnet.Data;

public sealed class SqlMaintenancePersistence : IMaintenancePersistence
{
    private readonly ApplicationDbContext _dbContext;

    public SqlMaintenancePersistence(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<MaintenanceRecord>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.MaintenanceRecords.AsNoTracking()
            .OrderByDescending(record => record.ScheduledDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<MaintenanceRecord>> GetForAssetAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.MaintenanceRecords.AsNoTracking()
            .Where(record => record.AssetId == assetId)
            .OrderByDescending(record => record.ScheduledDate)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<MaintenanceRecord?> GetByIdAsync(
        int maintenanceId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.MaintenanceRecords.AsNoTracking()
            .FirstOrDefaultAsync(record => record.Id == maintenanceId, cancellationToken);
    }

    public async Task<int> AddAsync(
        MaintenanceRecord maintenanceRecord,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(maintenanceRecord);
        _dbContext.MaintenanceRecords.Add(maintenanceRecord);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return maintenanceRecord.Id;
    }

    public async Task UpdateAsync(
        MaintenanceRecord maintenanceRecord,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(maintenanceRecord);
        _dbContext.MaintenanceRecords.Update(maintenanceRecord);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int maintenanceId, CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.MaintenanceRecords
            .FirstOrDefaultAsync(candidate => candidate.Id == maintenanceId, cancellationToken)
            .ConfigureAwait(false);
        if (record is null)
        {
            return;
        }

        _dbContext.MaintenanceRecords.Remove(record);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
