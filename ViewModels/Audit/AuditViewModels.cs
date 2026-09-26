using System.ComponentModel.DataAnnotations;

namespace team_6_dotnet.ViewModels.Audit;

public sealed class AuditIndexViewModel
{
    public IList<AuditListItemViewModel> Entries { get; set; } = new List<AuditListItemViewModel>();

    public int? ActorUserId { get; set; }

    public string? ActionFilter { get; set; }

    public string? EntityType { get; set; }

    public int? EntityId { get; set; }

    [DataType(DataType.Date)]
    public DateTime? FromDate { get; set; }

    [DataType(DataType.Date)]
    public DateTime? ToDate { get; set; }

    public bool? Succeeded { get; set; }
}

public class AuditListItemViewModel
{
    public int Id { get; set; }

    public int? ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? EntityType { get; set; }

    public int? EntityId { get; set; }

    public DateTime Timestamp { get; set; }

    public string? Description { get; set; }

    public string? IpAddress { get; set; }

    public bool Succeeded { get; set; }

    public string? FailureReason { get; set; }
}

public sealed class AuditDetailsViewModel : AuditListItemViewModel
{
    public string? CorrelationId { get; set; }
}