using team_6_dotnet.Models.Maintenance;

namespace team_6_dotnet.Services.Maintenance;

public interface IMaintenancePersistence
{
    Task<IReadOnlyList<MaintenanceRecord>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MaintenanceRecord>> GetForAssetAsync(int assetId, CancellationToken cancellationToken = default);

    Task<MaintenanceRecord?> GetByIdAsync(int maintenanceId, CancellationToken cancellationToken = default);

    Task<int> AddAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken = default);

    Task UpdateAsync(MaintenanceRecord maintenanceRecord, CancellationToken cancellationToken = default);

    Task DeleteAsync(int maintenanceId, CancellationToken cancellationToken = default);
}
