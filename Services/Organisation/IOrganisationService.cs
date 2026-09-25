namespace team_6_dotnet.Services.Organisation;

public interface IOrganisationService
{
    Task<IReadOnlyList<OrganisationSummary>> GetOrganisationsAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default);

    Task<OrganisationDetails?> GetOrganisationByIdAsync(
        int organisationId,
        CancellationToken cancellationToken = default);

    Task<int> CreateAsync(OrganisationWriteData data, CancellationToken cancellationToken = default);

    Task UpdateAsync(int organisationId, OrganisationWriteData data, CancellationToken cancellationToken = default);

    Task ActivateAsync(int organisationId, CancellationToken cancellationToken = default);

    Task DeactivateAsync(int organisationId, CancellationToken cancellationToken = default);
}

public class OrganisationSummary
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string? ContactEmail { get; init; }

    public string? ContactPhone { get; init; }

    public bool IsActive { get; init; }
}

public sealed class OrganisationDetails : OrganisationSummary
{
    public string? ContactName { get; init; }

    public string? AddressLine1 { get; init; }

    public string? AddressLine2 { get; init; }

    public string? City { get; init; }

    public string? Region { get; init; }

    public string? PostalCode { get; init; }

    public string? Country { get; init; }

    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}

public sealed class OrganisationWriteData
{
    public string Name { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public string? ContactName { get; init; }

    public string? ContactEmail { get; init; }

    public string? ContactPhone { get; init; }

    public string? AddressLine1 { get; init; }

    public string? AddressLine2 { get; init; }

    public string? City { get; init; }

    public string? Region { get; init; }

    public string? PostalCode { get; init; }

    public string? Country { get; init; }

    public bool IsActive { get; init; } = true;
}