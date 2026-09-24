namespace team_6_dotnet.ViewModels.Audit;

/// <summary>
/// Activity history screen. Filters use primitive IDs and type names, not other modules' entities.
/// </summary>
public class AuditHistoryViewModel
{
    public int? ActorUserId { get; set; }

    public string? Action { get; set; }

    public string? EntityType { get; set; }

    public int? EntityId { get; set; }

    public DateTime? FromUtc { get; set; }

    public DateTime? ToUtc { get; set; }

    public bool? Succeeded { get; set; }

    public IList<AuditHistoryItemViewModel> Items { get; set; } = new List<AuditHistoryItemViewModel>();
}

/// <summary>
/// One row on the activity history screen.
/// </summary>
public class AuditHistoryItemViewModel
{
    public int Id { get; set; }

    public int? ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public int? EntityId { get; set; }

    public DateTime Timestamp { get; set; }

    public string? Description { get; set; }

    public string? IpAddress { get; set; }

    public string? CorrelationId { get; set; }

    public bool Succeeded { get; set; }

    public string? FailureReason { get; set; }
}
