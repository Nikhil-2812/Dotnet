using System.ComponentModel.DataAnnotations;

namespace team_6_dotnet.ViewModels;

public sealed class NotificationIndexViewModel
{
    public IList<NotificationListItemViewModel> Notifications { get; set; } = new List<NotificationListItemViewModel>();

    public int UnreadCount { get; set; }

    public bool? UnreadOnly { get; set; }
}

public sealed class NotificationListItemViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }
}

public sealed class TestEmailViewModel
{
    [Required, EmailAddress]
    [Display(Name = "Recipient")]
    public string To { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Subject { get; set; } = "Test email";

    [Required, StringLength(2000)]
    public string Body { get; set; } = string.Empty;
}

public sealed class SentEmailListItemViewModel
{
    public int Id { get; set; }

    public string To { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public DateTime SentAt { get; set; }
}
