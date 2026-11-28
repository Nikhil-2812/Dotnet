using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Models.Notifications;
using team_6_dotnet.Services.Notifications;

namespace team_6_dotnet.Data;

public sealed class SqlEmailService : IEmailService
{
    private readonly ApplicationDbContext _dbContext;

    public SqlEmailService(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (string.IsNullOrWhiteSpace(message.To)
            || string.IsNullOrWhiteSpace(message.Subject)
            || string.IsNullOrWhiteSpace(message.Body))
        {
            throw new ArgumentException("Recipient, subject, and body are required.");
        }

        message.SentAt = DateTime.UtcNow;
        _dbContext.EmailMessages.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<EmailMessage>> GetSentAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.EmailMessages.AsNoTracking()
            .OrderByDescending(message => message.SentAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
