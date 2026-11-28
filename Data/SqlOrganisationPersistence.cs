using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Services.Organisation;
using OrganisationModel = team_6_dotnet.Models.Organisation.Organisation;

namespace team_6_dotnet.Data;

public sealed class SqlOrganisationPersistence : IOrganisationPersistence
{
    private readonly ApplicationDbContext _dbContext;

    public SqlOrganisationPersistence(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<OrganisationModel>> GetOrganisationsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Organisations.AsNoTracking()
            .OrderBy(organisation => organisation.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<OrganisationModel?> GetOrganisationByIdAsync(
        int organisationId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Organisations.AsNoTracking()
            .FirstOrDefaultAsync(organisation => organisation.Id == organisationId, cancellationToken);
    }

    public Task<OrganisationModel?> GetOrganisationByNameAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Organisations.AsNoTracking()
            .FirstOrDefaultAsync(organisation => organisation.Name == name, cancellationToken);
    }

    public Task<OrganisationModel?> GetOrganisationByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.Organisations.AsNoTracking()
            .FirstOrDefaultAsync(organisation => organisation.Code == code, cancellationToken);
    }

    public async Task<int> AddOrganisationAsync(
        OrganisationModel organisation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(organisation);
        _dbContext.Organisations.Add(organisation);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return organisation.Id;
    }

    public async Task UpdateOrganisationAsync(
        OrganisationModel organisation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(organisation);
        _dbContext.Organisations.Update(organisation);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
