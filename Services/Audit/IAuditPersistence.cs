using team_6_dotnet.Models.Audit;

namespace team_6_dotnet.Services.Audit;

/// <summary>
/// Persistence port for append-only audit history. A later adapter should implement this with the
/// shared DbContext. This module does not ship an in-memory or fake database.
/// Implementations must not expose update or delete of audit rows.
/// </summary>
public interface IAuditPersistence
{
    /// <summary>Appends a new audit row and returns its identifier.</summary>
    Task<int> AppendAsync(AuditLog entry, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns matching audit rows. Ordering newest-first is applied by <see cref="IAuditService"/>.
    /// </summary>
    Task<IReadOnlyList<AuditLog>> QueryAsync(AuditQueryCriteria criteria, CancellationToken cancellationToken = default);

    Task<AuditLog?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
