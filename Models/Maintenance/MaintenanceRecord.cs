namespace team_6_dotnet.Models.Maintenance;

public class MaintenanceRecord
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public DateTime ScheduledDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    public MaintenanceStatus Status { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? AssignedTo { get; set; }

    public decimal? Cost { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public enum MaintenanceStatus
{
    Scheduled,
    InProgress,
    Completed,
    Cancelled
}
