namespace team_6_dotnet.Services.Notifications;

public interface INotificationService
{
    Task<int> CreateAsync(NotificationWriteData data, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationSummary>> GetForUserAsync(
        int userId,
        bool? unreadOnly = null,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(int userId, CancellationToken cancellationToken = default);

    Task MarkAsReadAsync(int userId, int notificationId, CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(int userId, CancellationToken cancellationToken = default);

    Task DeleteAsync(int userId, int notificationId, CancellationToken cancellationToken = default);
}

public sealed class NotificationWriteData
{
    public int UserId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string Type { get; init; } = "Information";
}

public sealed class NotificationSummary
{
    public int Id { get; init; }

    public int UserId { get; init; }

    public string Title { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string Type { get; init; } = string.Empty;

    public bool IsRead { get; init; }

    public DateTime CreatedAt { get; init; }
}