using team_6_dotnet.Models.Notifications;

namespace team_6_dotnet.Services.Notifications;

public interface IEmailService
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EmailMessage>> GetSentAsync(CancellationToken cancellationToken = default);
}