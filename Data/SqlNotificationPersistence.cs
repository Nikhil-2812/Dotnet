using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Models.Notifications;
using team_6_dotnet.Services.Notifications;

namespace team_6_dotnet.Data;

public sealed class SqlNotificationPersistence : INotificationPersistence
{
    private readonly ApplicationDbContext _dbContext;

    public SqlNotificationPersistence(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Notification>> GetForUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Notifications.AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<Notification?> GetByIdAsync(
        int notificationId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Notifications.AsNoTracking()
            .FirstOrDefaultAsync(notification => notification.Id == notificationId, cancellationToken);
    }

    public async Task AddAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        _dbContext.Notifications.Add(notification);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        _dbContext.Notifications.Update(notification);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int notificationId, CancellationToken cancellationToken = default)
    {
        var notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(candidate => candidate.Id == notificationId, cancellationToken)
            .ConfigureAwait(false);
        if (notification is null)
        {
            return;
        }

        _dbContext.Notifications.Remove(notification);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
