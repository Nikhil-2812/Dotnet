namespace team_6_dotnet.Models.Audit;

/// <summary>
/// Append-only application-level audit row. Distinct from inventory AssetLifecycleEvent.
/// Cross-module references are primitive IDs and type names only.
/// </summary>
public class AuditLog
{
    public int Id { get; set; }

    /// <summary>User ID of the actor. Users module owns the User entity.</summary>
    public int? ActorUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    /// <summary>Owning module's entity name, e.g. "Asset". Not an entity type reference.</summary>
    public string? EntityType { get; set; }

    /// <summary>Primitive identifier of the related record in another module.</summary>
    public int? EntityId { get; set; }

    public DateTime Timestamp { get; set; }

    public string? Description { get; set; }

    public string? IpAddress { get; set; }

    public string? CorrelationId { get; set; }

    public bool Succeeded { get; set; }

    public string? FailureReason { get; set; }
}
