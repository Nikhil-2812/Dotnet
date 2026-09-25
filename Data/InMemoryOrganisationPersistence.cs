using team_6_dotnet.Models.Organisation;
using OrganisationModel = team_6_dotnet.Models.Organisation.Organisation;
using team_6_dotnet.Services.Organisation;

namespace team_6_dotnet.Data;

/// <summary>
/// Development adapter for Organisation Management. Replace with a database adapter later.
/// </summary>
public sealed class InMemoryOrganisationPersistence : IOrganisationPersistence
{
    private readonly object _gate = new();
    private readonly List<OrganisationModel> _organisations = new();
    private int _nextOrganisationId = 1;

    public InMemoryOrganisationPersistence()
    {
        var now = DateTime.UtcNow;
        AddSeed(new OrganisationModel
        {
            Name = "Northwind Operations",
            Code = "NORTHWIND",
            ContactName = "Operations Desk",
            ContactEmail = "operations@northwind.example",
            ContactPhone = "+1 555 0100",
            AddressLine1 = "100 Market Street",
            City = "Seattle",
            Region = "WA",
            PostalCode = "98101",
            Country = "United States",
            CreatedAt = now,
            UpdatedAt = now
        });
    }

    public Task<IReadOnlyList<OrganisationModel>> GetOrganisationsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<OrganisationModel>>(_organisations.ToList());
        }
    }

    public Task<OrganisationModel?> GetOrganisationByIdAsync(int organisationId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_organisations.FirstOrDefault(organisation => organisation.Id == organisationId));
        }
    }

    public Task<OrganisationModel?> GetOrganisationByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_organisations.FirstOrDefault(organisation =>
                string.Equals(organisation.Name, name, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public Task<OrganisationModel?> GetOrganisationByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_organisations.FirstOrDefault(organisation =>
                string.Equals(organisation.Code, code, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public Task<int> AddOrganisationAsync(OrganisationModel organisation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(organisation);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            organisation.Id = _nextOrganisationId++;
            _organisations.Add(organisation);
            return Task.FromResult(organisation.Id);
        }
    }

    public Task UpdateOrganisationAsync(OrganisationModel organisation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(organisation);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _organisations.FindIndex(item => item.Id == organisation.Id);
            if (index >= 0)
            {
                _organisations[index] = organisation;
            }

            return Task.CompletedTask;
        }
    }

    private void AddSeed(OrganisationModel organisation)
    {
        organisation.Id = _nextOrganisationId++;
        _organisations.Add(organisation);
    }
}