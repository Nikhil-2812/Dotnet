using team_6_dotnet.Models.Audit;
using team_6_dotnet.Services.Audit;

namespace team_6_dotnet.Data;

/// <summary>
/// Development adapter for the append-only audit trail.
/// </summary>
public sealed class InMemoryAuditPersistence : IAuditPersistence
{
    private readonly object _gate = new();
    private readonly List<AuditLog> _entries = new();
    private int _nextId = 1;

    public InMemoryAuditPersistence()
    {
        AppendSeed(new AuditLog
        {
            ActorUserId = 1,
            Action = AuditActions.Administrative,
            EntityType = "System",
            Description = "Audit trail initialized.",
            Timestamp = DateTime.UtcNow.AddMinutes(-2),
            Succeeded = true
        });
    }

    public Task<int> AppendAsync(AuditLog entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            entry.Id = _nextId++;
            _entries.Add(entry);
            return Task.FromResult(entry.Id);
        }
    }

    public Task<IReadOnlyList<AuditLog>> QueryAsync(
        AuditQueryCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<AuditLog>>(_entries.ToList());
        }
    }

    public Task<AuditLog?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_entries.FirstOrDefault(entry => entry.Id == id));
        }
    }

    private void AppendSeed(AuditLog entry)
    {
        entry.Id = _nextId++;
        _entries.Add(entry);
    }
}