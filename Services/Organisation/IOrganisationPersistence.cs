using team_6_dotnet.Models.Organisation;
using OrganisationModel = team_6_dotnet.Models.Organisation.Organisation;

namespace team_6_dotnet.Services.Organisation;

public interface IOrganisationPersistence
{
    Task<IReadOnlyList<OrganisationModel>> GetOrganisationsAsync(CancellationToken cancellationToken = default);

    Task<OrganisationModel?> GetOrganisationByIdAsync(int organisationId, CancellationToken cancellationToken = default);

    Task<OrganisationModel?> GetOrganisationByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<OrganisationModel?> GetOrganisationByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<int> AddOrganisationAsync(OrganisationModel organisation, CancellationToken cancellationToken = default);

    Task UpdateOrganisationAsync(OrganisationModel organisation, CancellationToken cancellationToken = default);
}