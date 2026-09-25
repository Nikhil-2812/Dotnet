using team_6_dotnet.Models.Notifications;

namespace team_6_dotnet.Services.Notifications;

public interface INotificationPersistence
{
    Task<IReadOnlyList<Notification>> GetForUserAsync(int userId, CancellationToken cancellationToken = default);

    Task<Notification?> GetByIdAsync(int notificationId, CancellationToken cancellationToken = default);

    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);

    Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default);

    Task DeleteAsync(int notificationId, CancellationToken cancellationToken = default);
}