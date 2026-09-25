using System.Net.Mail;
using team_6_dotnet.Models.Organisation;
using OrganisationModel = team_6_dotnet.Models.Organisation.Organisation;

namespace team_6_dotnet.Services.Organisation;

public sealed class OrganisationService : IOrganisationService
{
    private readonly IOrganisationPersistence _persistence;

    public OrganisationService(IOrganisationPersistence persistence)
    {
        ArgumentNullException.ThrowIfNull(persistence);
        _persistence = persistence;
    }

    public async Task<IReadOnlyList<OrganisationSummary>> GetOrganisationsAsync(
        bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var organisations = await _persistence.GetOrganisationsAsync(cancellationToken).ConfigureAwait(false);
        return organisations
            .Where(organisation => activeOnly is null || organisation.IsActive == activeOnly.Value)
            .OrderBy(organisation => organisation.Name)
            .Select(ToSummary)
            .ToList();
    }

    public async Task<OrganisationDetails?> GetOrganisationByIdAsync(
        int organisationId,
        CancellationToken cancellationToken = default)
    {
        var organisation = await _persistence.GetOrganisationByIdAsync(organisationId, cancellationToken)
            .ConfigureAwait(false);
        return organisation is null ? null : ToDetails(organisation);
    }

    public async Task<int> CreateAsync(OrganisationWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var name = NormalizeRequired(data.Name, "Organisation name");
        var code = NormalizeRequired(data.Code, "Organisation code").ToUpperInvariant();
        await EnsureUniqueAsync(name, code, null, cancellationToken).ConfigureAwait(false);

        var now = DateTime.UtcNow;
        return await _persistence.AddOrganisationAsync(ToEntity(data, name, code, now), cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task UpdateAsync(
        int organisationId,
        OrganisationWriteData data,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var organisation = await RequireAsync(organisationId, cancellationToken).ConfigureAwait(false);
        var name = NormalizeRequired(data.Name, "Organisation name");
        var code = NormalizeRequired(data.Code, "Organisation code").ToUpperInvariant();
        await EnsureUniqueAsync(name, code, organisationId, cancellationToken).ConfigureAwait(false);

        Apply(organisation, data, name, code);
        organisation.UpdatedAt = DateTime.UtcNow;
        await _persistence.UpdateOrganisationAsync(organisation, cancellationToken).ConfigureAwait(false);
    }

    public Task ActivateAsync(int organisationId, CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(organisationId, true, cancellationToken);
    }

    public Task DeactivateAsync(int organisationId, CancellationToken cancellationToken = default)
    {
        return SetActiveAsync(organisationId, false, cancellationToken);
    }

    private async Task SetActiveAsync(int organisationId, bool isActive, CancellationToken cancellationToken)
    {
        var organisation = await RequireAsync(organisationId, cancellationToken).ConfigureAwait(false);
        organisation.IsActive = isActive;
        organisation.UpdatedAt = DateTime.UtcNow;
        await _persistence.UpdateOrganisationAsync(organisation, cancellationToken).ConfigureAwait(false);
    }

    private async Task EnsureUniqueAsync(
        string name,
        string code,
        int? exceptOrganisationId,
        CancellationToken cancellationToken)
    {
        var existingName = await _persistence.GetOrganisationByNameAsync(name, cancellationToken).ConfigureAwait(false);
        if (existingName is not null && existingName.Id != exceptOrganisationId)
        {
            throw new InvalidOperationException($"Organisation name '{name}' is already in use.");
        }

        var existingCode = await _persistence.GetOrganisationByCodeAsync(code, cancellationToken).ConfigureAwait(false);
        if (existingCode is not null && existingCode.Id != exceptOrganisationId)
        {
            throw new InvalidOperationException($"Organisation code '{code}' is already in use.");
        }
    }

    private async Task<OrganisationModel> RequireAsync(int organisationId, CancellationToken cancellationToken)
    {
        return await _persistence.GetOrganisationByIdAsync(organisationId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Organisation {organisationId} was not found.");
    }

    private static OrganisationModel ToEntity(OrganisationWriteData data, string name, string code, DateTime now)
    {
        var organisation = new OrganisationModel { CreatedAt = now };
        Apply(organisation, data, name, code);
        organisation.UpdatedAt = now;
        return organisation;
    }

    private static void Apply(OrganisationModel organisation, OrganisationWriteData data, string name, string code)
    {
        organisation.Name = name;
        organisation.Code = code;
        organisation.ContactName = NormalizeOptional(data.ContactName);
        organisation.ContactEmail = NormalizeEmail(data.ContactEmail);
        organisation.ContactPhone = NormalizeOptional(data.ContactPhone);
        organisation.AddressLine1 = NormalizeOptional(data.AddressLine1);
        organisation.AddressLine2 = NormalizeOptional(data.AddressLine2);
        organisation.City = NormalizeOptional(data.City);
        organisation.Region = NormalizeOptional(data.Region);
        organisation.PostalCode = NormalizeOptional(data.PostalCode);
        organisation.Country = NormalizeOptional(data.Country);
        organisation.IsActive = data.IsActive;
    }

    private static OrganisationSummary ToSummary(OrganisationModel organisation) => new()
    {
        Id = organisation.Id,
        Name = organisation.Name,
        Code = organisation.Code,
        ContactEmail = organisation.ContactEmail,
        ContactPhone = organisation.ContactPhone,
        IsActive = organisation.IsActive
    };

    private static OrganisationDetails ToDetails(OrganisationModel organisation) => new()
    {
        Id = organisation.Id,
        Name = organisation.Name,
        Code = organisation.Code,
        ContactName = organisation.ContactName,
        ContactEmail = organisation.ContactEmail,
        ContactPhone = organisation.ContactPhone,
        AddressLine1 = organisation.AddressLine1,
        AddressLine2 = organisation.AddressLine2,
        City = organisation.City,
        Region = organisation.Region,
        PostalCode = organisation.PostalCode,
        Country = organisation.Country,
        IsActive = organisation.IsActive,
        CreatedAt = organisation.CreatedAt,
        UpdatedAt = organisation.UpdatedAt
    };

    private static string NormalizeRequired(string? value, string fieldName)
    {
        var normalized = value?.Trim() ?? string.Empty;
        return normalized.Length == 0
            ? throw new ArgumentException($"{fieldName} is required.", fieldName)
            : normalized;
    }

    private static string? NormalizeEmail(string? value)
    {
        var normalized = NormalizeOptional(value);
        if (normalized is null)
        {
            return null;
        }

        try
        {
            _ = new MailAddress(normalized);
        }
        catch (FormatException)
        {
            throw new ArgumentException("Enter a valid contact email address.", nameof(value));
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }
}