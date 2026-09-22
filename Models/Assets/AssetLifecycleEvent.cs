namespace team_6_dotnet.Models.Assets;

/// <summary>
/// Append-only inventory lifecycle history row. Distinct from Audit-module AuditLog.
/// </summary>
public class AssetLifecycleEvent
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public AssetStatus? FromStatus { get; set; }

    public AssetStatus? ToStatus { get; set; }

    public AssetCondition? Condition { get; set; }

    /// <summary>User ID of the actor. Users module owns the User entity.</summary>
    public int? ActorUserId { get; set; }

    public DateTime OccurredAt { get; set; }

    public string Reason { get; set; } = string.Empty;

    public Asset Asset { get; set; } = null!;
}
