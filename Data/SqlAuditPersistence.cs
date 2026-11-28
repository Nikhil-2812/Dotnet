using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Models.Audit;
using team_6_dotnet.Services.Audit;

namespace team_6_dotnet.Data;

public sealed class SqlAuditPersistence : IAuditPersistence
{
    private readonly ApplicationDbContext _dbContext;

    public SqlAuditPersistence(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<int> AppendAsync(AuditLog entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        _dbContext.AuditLogs.Add(entry);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return entry.Id;
    }

    public async Task<IReadOnlyList<AuditLog>> QueryAsync(
        AuditQueryCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        IQueryable<AuditLog> query = _dbContext.AuditLogs.AsNoTracking();
        if (criteria.ActorUserId is int actorUserId)
        {
            query = query.Where(entry => entry.ActorUserId == actorUserId);
        }

        if (!string.IsNullOrWhiteSpace(criteria.Action))
        {
            query = query.Where(entry => entry.Action == criteria.Action);
        }

        if (!string.IsNullOrWhiteSpace(criteria.EntityType))
        {
            query = query.Where(entry => entry.EntityType == criteria.EntityType);
        }

        if (criteria.EntityId is int entityId)
        {
            query = query.Where(entry => entry.EntityId == entityId);
        }

        if (criteria.FromUtc is DateTime fromUtc)
        {
            query = query.Where(entry => entry.Timestamp >= fromUtc);
        }

        if (criteria.ToUtc is DateTime toUtc)
        {
            query = query.Where(entry => entry.Timestamp <= toUtc);
        }

        if (criteria.Succeeded is bool succeeded)
        {
            query = query.Where(entry => entry.Succeeded == succeeded);
        }

        return await query
            .OrderByDescending(entry => entry.Timestamp)
            .ThenByDescending(entry => entry.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<AuditLog?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return _dbContext.AuditLogs.AsNoTracking()
            .FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);
    }
}
