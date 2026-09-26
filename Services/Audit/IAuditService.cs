namespace team_6_dotnet.Services.Audit;

/// <summary>
/// Application-level audit trail and activity history.
/// Other modules record events through this contract using primitive IDs; they do not share entity types.
/// Distinct from inventory-owned AssetLifecycleEvent history.
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// Appends one audit event. There is no update or delete API; history is preserved.
    /// </summary>
    Task<int> RecordAsync(AuditWriteData data, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns activity history matching primitive filters, newest first.
    /// </summary>
    Task<IReadOnlyList<AuditRecord>> QueryAsync(AuditQueryCriteria criteria, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns a single audit row, or null if it does not exist.
    /// </summary>
    Task<AuditRecord?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}

/// <summary>
/// Documented action names other modules may use. Values are strings; unknown actions are allowed.
/// </summary>
public static class AuditActions
{
    public const string Create = "Create";
    public const string Update = "Update";
    public const string DeleteAttempt = "DeleteAttempt";
    public const string Delete = "Delete";
    public const string Login = "Login";
    public const string Register = "Register";
    public const string Logout = "Logout";
    public const string PasswordChange = "PasswordChange";
    public const string Assignment = "Assignment";
    public const string Return = "Return";
    public const string StatusChange = "StatusChange";
    public const string PermissionChange = "PermissionChange";
    public const string RoleChange = "RoleChange";
    public const string Administrative = "Administrative";
}

/// <summary>
/// Write payload for one application-level audit event. No User, Asset, or other module types.
/// </summary>
public sealed class AuditWriteData
{
    /// <summary>User ID of the actor when known. Users module owns the User entity.</summary>
    public int? ActorUserId { get; init; }

    public string Action { get; init; } = string.Empty;

    /// <summary>Entity name such as "Asset". Not an entity class.</summary>
    public string? EntityType { get; init; }

    public int? EntityId { get; init; }

    /// <summary>When omitted, the service records UTC now.</summary>
    public DateTime? Timestamp { get; init; }

    public string? Description { get; init; }

    public string? IpAddress { get; init; }

    public string? CorrelationId { get; init; }

    public bool Succeeded { get; init; } = true;

    public string? FailureReason { get; init; }
}

/// <summary>
/// Primitive filter input for activity history. Unknown modules are referenced by ID and type name.
/// </summary>
public sealed class AuditQueryCriteria
{
    public int? ActorUserId { get; init; }

    public string? Action { get; init; }

    public string? EntityType { get; init; }

    public int? EntityId { get; init; }

    public DateTime? FromUtc { get; init; }

    public DateTime? ToUtc { get; init; }

    public bool? Succeeded { get; init; }
}

/// <summary>
/// Read model for activity history. No navigation to User or other module classes.
/// </summary>
public sealed class AuditRecord
{
    public int Id { get; init; }

    public int? ActorUserId { get; init; }

    public string Action { get; init; } = string.Empty;

    public string? EntityType { get; init; }

    public int? EntityId { get; init; }

    public DateTime Timestamp { get; init; }

    public string? Description { get; init; }

    public string? IpAddress { get; init; }

    public string? CorrelationId { get; init; }

    public bool Succeeded { get; init; }

    public string? FailureReason { get; init; }
}
