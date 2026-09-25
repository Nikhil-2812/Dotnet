using team_6_dotnet.Models.Notifications;

namespace team_6_dotnet.Services.Notifications;

public sealed class NotificationService : INotificationService
{
    private readonly INotificationPersistence _persistence;

    public NotificationService(INotificationPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<int> CreateAsync(NotificationWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.UserId <= 0)
        {
            throw new ArgumentException("User ID must be positive.", nameof(data.UserId));
        }

        var notification = new Notification
        {
            UserId = data.UserId,
            Title = Required(data.Title, "Title"),
            Message = Required(data.Message, "Message"),
            Type = string.IsNullOrWhiteSpace(data.Type) ? "Information" : data.Type.Trim(),
            CreatedAt = DateTime.UtcNow
        };
        await _persistence.AddAsync(notification, cancellationToken).ConfigureAwait(false);
        return notification.Id;
    }

    public async Task<IReadOnlyList<NotificationSummary>> GetForUserAsync(
        int userId,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        var notifications = await _persistence.GetForUserAsync(userId, cancellationToken).ConfigureAwait(false);
        return notifications
            .Where(notification => unreadOnly is null || notification.IsRead != unreadOnly.Value)
            .OrderByDescending(notification => notification.CreatedAt)
            .Select(ToSummary)
            .ToList();
    }

    public async Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken = default)
    {
        ValidateUserId(userId);
        var notifications = await _persistence.GetForUserAsync(userId, cancellationToken).ConfigureAwait(false);
        return notifications.Count(notification => !notification.IsRead);
    }

    public async Task MarkAsReadAsync(int userId, int notificationId, CancellationToken cancellationToken = default)
    {
        var notification = await RequireOwnedAsync(userId, notificationId, cancellationToken).ConfigureAwait(false);
        notification.IsRead = true;
        await _persistence.UpdateAsync(notification, cancellationToken).ConfigureAwait(false);
    }

    public async Task MarkAllAsReadAsync(int userId, CancellationToken cancellationToken = default)
    {
        var notifications = await _persistence.GetForUserAsync(userId, cancellationToken).ConfigureAwait(false);
        foreach (var notification in notifications.Where(item => !item.IsRead))
        {
            notification.IsRead = true;
            await _persistence.UpdateAsync(notification, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task DeleteAsync(int userId, int notificationId, CancellationToken cancellationToken = default)
    {
        _ = await RequireOwnedAsync(userId, notificationId, cancellationToken).ConfigureAwait(false);
        await _persistence.DeleteAsync(notificationId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Notification> RequireOwnedAsync(int userId, int notificationId, CancellationToken cancellationToken)
    {
        ValidateUserId(userId);
        var notification = await _persistence.GetByIdAsync(notificationId, cancellationToken).ConfigureAwait(false);
        return notification is null || notification.UserId != userId
            ? throw new InvalidOperationException("Notification was not found.")
            : notification;
    }

    private static NotificationSummary ToSummary(Notification notification) => new()
    {
        Id = notification.Id,
        UserId = notification.UserId,
        Title = notification.Title,
        Message = notification.Message,
        Type = notification.Type,
        IsRead = notification.IsRead,
        CreatedAt = notification.CreatedAt
    };

    private static string Required(string? value, string fieldName)
    {
        var normalized = value?.Trim() ?? string.Empty;
        return normalized.Length == 0
            ? throw new ArgumentException($"{fieldName} is required.", fieldName)
            : normalized;
    }

    private static void ValidateUserId(int userId)
    {
        if (userId <= 0)
        {
            throw new ArgumentException("User ID must be positive.", nameof(userId));
        }
    }
}