namespace team_6_dotnet.Models.Notifications;

public sealed class Notification
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public string Type { get; set; } = "Information";

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; }
}