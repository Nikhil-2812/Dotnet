using team_6_dotnet.Models.Notifications;

namespace team_6_dotnet.Services.Notifications;

public sealed class InMemoryEmailService : IEmailService
{
    private readonly object _gate = new();
    private readonly List<EmailMessage> _sent = new();
    private int _nextId = 1;

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(message.To)
            || string.IsNullOrWhiteSpace(message.Subject)
            || string.IsNullOrWhiteSpace(message.Body))
        {
            throw new ArgumentException("Recipient, subject, and body are required.");
        }

        lock (_gate)
        {
            message.Id = _nextId++;
            message.SentAt = DateTime.UtcNow;
            _sent.Add(message);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<EmailMessage>> GetSentAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<EmailMessage>>(_sent.OrderByDescending(email => email.SentAt).ToList());
        }
    }
}