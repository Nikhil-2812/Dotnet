using System.Text.RegularExpressions;
using team_6_dotnet.Models.Audit;

namespace team_6_dotnet.Services.Audit;

/// <summary>
/// Application-level audit recording and activity queries. Persistence is supplied by
/// <see cref="IAuditPersistence"/>. Records are append-only.
/// </summary>
public sealed class AuditService : IAuditService
{
    private readonly IAuditPersistence _persistence;

    public AuditService(IAuditPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<int> RecordAsync(AuditWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);

        var action = AuditRules.NormalizeRequired(data.Action, nameof(data.Action));
        var entityType = AuditRules.NormalizeOptional(data.EntityType);
        var description = AuditRules.NormalizeOptional(data.Description);
        var ipAddress = AuditRules.NormalizeOptional(data.IpAddress);
        var correlationId = AuditRules.NormalizeOptional(data.CorrelationId);
        var failureReason = data.Succeeded ? null : AuditRules.NormalizeOptional(data.FailureReason);

        AuditRules.ValidatePositiveId(data.ActorUserId, nameof(data.ActorUserId));
        AuditRules.ValidatePositiveId(data.EntityId, nameof(data.EntityId));
        AuditRules.ValidateEntityPair(entityType, data.EntityId);
        AuditRules.RejectSensitivePayload(action, nameof(data.Action));
        AuditRules.RejectSensitivePayload(entityType, nameof(data.EntityType));
        AuditRules.RejectSensitivePayload(description, nameof(data.Description));
        AuditRules.RejectSensitivePayload(ipAddress, nameof(data.IpAddress));
        AuditRules.RejectSensitivePayload(correlationId, nameof(data.CorrelationId));
        AuditRules.RejectSensitivePayload(failureReason, nameof(data.FailureReason));

        var entry = new AuditLog
        {
            ActorUserId = data.ActorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = data.EntityId,
            Timestamp = AuditRules.ToUtcTimestamp(data.Timestamp),
            Description = description,
            IpAddress = ipAddress,
            CorrelationId = correlationId,
            Succeeded = data.Succeeded,
            FailureReason = failureReason
        };

        return await _persistence.AppendAsync(entry, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AuditRecord>> QueryAsync(
        AuditQueryCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);

        var normalized = AuditRules.NormalizeQuery(criteria);
        var entries = await _persistence.QueryAsync(normalized, cancellationToken).ConfigureAwait(false);
        return entries
            .Where(entry => AuditRules.Matches(entry, normalized))
            .Select(AuditMapping.ToRecord)
            .OrderByDescending(record => record.Timestamp)
            .ThenByDescending(record => record.Id)
            .ToList();
    }

    public async Task<AuditRecord?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        AuditRules.ValidatePositiveId(id, nameof(id));
        var entry = await _persistence.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return entry is null ? null : AuditMapping.ToRecord(entry);
    }
}

internal static class AuditRules
{
    private static readonly Regex JwtPattern = new(
        @"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly string[] SensitiveMarkers =
    [
        "password=",
        "password:",
        "pwd=",
        "pwd:",
        "secret=",
        "secret:",
        "token=",
        "token:",
        "access_token",
        "accesstoken",
        "refresh_token",
        "refreshtoken",
        "id_token",
        "bearer ",
        "authorization:",
        "jwt="
    ];

    public static string NormalizeRequired(string? value, string fieldName)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new ArgumentException($"{fieldName} is required.", fieldName);
        }

        return trimmed;
    }

    public static string? NormalizeOptional(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    public static void ValidatePositiveId(int id, string paramName)
    {
        if (id <= 0)
        {
            throw new ArgumentException($"{paramName} must be a positive identifier.", paramName);
        }
    }

    public static void ValidatePositiveId(int? id, string paramName)
    {
        if (id is int value && value <= 0)
        {
            throw new ArgumentException($"{paramName} must be a positive identifier when supplied.", paramName);
        }
    }

    public static void ValidateEntityPair(string? entityType, int? entityId)
    {
        if (entityId is not null && string.IsNullOrEmpty(entityType))
        {
            throw new ArgumentException("EntityType is required when EntityId is supplied.", nameof(entityType));
        }
    }

    public static DateTime ToUtcTimestamp(DateTime? timestamp)
    {
        if (timestamp is null)
        {
            return DateTime.UtcNow;
        }

        var value = timestamp.Value;
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }

    public static AuditQueryCriteria NormalizeQuery(AuditQueryCriteria criteria)
    {
        ValidatePositiveId(criteria.ActorUserId, nameof(criteria.ActorUserId));
        ValidatePositiveId(criteria.EntityId, nameof(criteria.EntityId));

        var action = NormalizeOptional(criteria.Action);
        var entityType = NormalizeOptional(criteria.EntityType);
        var fromUtc = criteria.FromUtc is null ? (DateTime?)null : ToUtcTimestamp(criteria.FromUtc);
        var toUtc = criteria.ToUtc is null ? (DateTime?)null : ToUtcTimestamp(criteria.ToUtc);

        if (fromUtc is not null && toUtc is not null && fromUtc > toUtc)
        {
            throw new ArgumentException("FromUtc cannot be after ToUtc.", nameof(criteria));
        }

        return new AuditQueryCriteria
        {
            ActorUserId = criteria.ActorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = criteria.EntityId,
            FromUtc = fromUtc,
            ToUtc = toUtc,
            Succeeded = criteria.Succeeded
        };
    }

    public static bool Matches(AuditLog entry, AuditQueryCriteria criteria)
    {
        if (criteria.ActorUserId is int actorUserId && entry.ActorUserId != actorUserId)
        {
            return false;
        }

        if (criteria.Action is string action
            && !string.Equals(entry.Action, action, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (criteria.EntityType is string entityType
            && !string.Equals(entry.EntityType, entityType, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (criteria.EntityId is int entityId && entry.EntityId != entityId)
        {
            return false;
        }

        if (criteria.FromUtc is DateTime fromUtc && entry.Timestamp < fromUtc)
        {
            return false;
        }

        if (criteria.ToUtc is DateTime toUtc && entry.Timestamp > toUtc)
        {
            return false;
        }

        if (criteria.Succeeded is bool succeeded && entry.Succeeded != succeeded)
        {
            return false;
        }

        return true;
    }

    public static void RejectSensitivePayload(string? value, string fieldName)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        if (JwtPattern.IsMatch(value))
        {
            throw new ArgumentException($"{fieldName} must not contain authentication tokens or secrets.", fieldName);
        }

        var lowered = value.ToLowerInvariant();
        if (SensitiveMarkers.Any(marker => lowered.Contains(marker, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"{fieldName} must not contain passwords, tokens, or other secrets.", fieldName);
        }
    }
}

internal static class AuditMapping
{
    public static AuditRecord ToRecord(AuditLog entry)
    {
        return new AuditRecord
        {
            Id = entry.Id,
            ActorUserId = entry.ActorUserId,
            Action = entry.Action,
            EntityType = entry.EntityType,
            EntityId = entry.EntityId,
            Timestamp = entry.Timestamp,
            Description = entry.Description,
            IpAddress = entry.IpAddress,
            CorrelationId = entry.CorrelationId,
            Succeeded = entry.Succeeded,
            FailureReason = entry.FailureReason
        };
    }
}
