using team_6_dotnet.Models.Notifications;

namespace team_6_dotnet.Services.Notifications;

public sealed class InMemoryNotificationPersistence : INotificationPersistence
{
    private readonly object _gate = new();
    private readonly List<Notification> _notifications = new();
    private int _nextId = 1;

    public InMemoryNotificationPersistence()
    {
        AddSeed(new Notification
        {
            UserId = 1,
            Title = "Welcome to the inventory workspace",
            Message = "Your notification centre is ready.",
            Type = "Information",
            CreatedAt = DateTime.UtcNow.AddMinutes(-5)
        });
    }

    public Task<IReadOnlyList<Notification>> GetForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Notification>>(
                _notifications.Where(notification => notification.UserId == userId).ToList());
        }
    }

    public Task<Notification?> GetByIdAsync(int notificationId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_notifications.FirstOrDefault(notification => notification.Id == notificationId));
        }
    }

    public Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            notification.Id = _nextId++;
            _notifications.Add(notification);
            return Task.CompletedTask;
        }
    }

    public Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _notifications.FindIndex(item => item.Id == notification.Id);
            if (index >= 0)
            {
                _notifications[index] = notification;
            }

            return Task.CompletedTask;
        }
    }

    public Task DeleteAsync(int notificationId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _notifications.RemoveAll(notification => notification.Id == notificationId);
            return Task.CompletedTask;
        }
    }

    private void AddSeed(Notification notification)
    {
        notification.Id = _nextId++;
        _notifications.Add(notification);
    }
}