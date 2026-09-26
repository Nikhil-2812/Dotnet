using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Organisation;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize(Policy = PermissionCodes.OrganisationManage)]
public sealed class OrganisationsController : Controller
{
    private readonly IOrganisationService _organisationService;

    public OrganisationsController(IOrganisationService organisationService)
    {
        ArgumentNullException.ThrowIfNull(organisationService);
        _organisationService = organisationService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(bool? activeOnly, CancellationToken cancellationToken = default)
    {
        var organisations = await _organisationService.GetOrganisationsAsync(activeOnly, cancellationToken)
            .ConfigureAwait(false);
        ViewData["ActiveOnly"] = activeOnly;
        return View(organisations.Select(ToListItem).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var organisation = await _organisationService.GetOrganisationByIdAsync(id, cancellationToken)
            .ConfigureAwait(false);
        return organisation is null ? NotFound() : View(ToDetailsModel(organisation));
    }

    [HttpGet]
    public IActionResult Create() => View(new OrganisationFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        OrganisationFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var id = await _organisationService.CreateAsync(ToWriteData(model), cancellationToken)
                .ConfigureAwait(false);
            TempData["SuccessMessage"] = "Organisation created successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var organisation = await _organisationService.GetOrganisationByIdAsync(id, cancellationToken)
            .ConfigureAwait(false);
        return organisation is null ? NotFound() : View(ToFormModel(organisation));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        OrganisationFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _organisationService.UpdateAsync(id, ToWriteData(model), cancellationToken)
                .ConfigureAwait(false);
            TempData["SuccessMessage"] = "Organisation updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id, CancellationToken cancellationToken = default)
    {
        return await SetActiveAsync(id, true, cancellationToken).ConfigureAwait(false);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken = default)
    {
        return await SetActiveAsync(id, false, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IActionResult> SetActiveAsync(int id, bool active, CancellationToken cancellationToken)
    {
        try
        {
            if (active)
            {
                await _organisationService.ActivateAsync(id, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await _organisationService.DeactivateAsync(id, cancellationToken).ConfigureAwait(false);
            }

            TempData["SuccessMessage"] = active
                ? "Organisation activated successfully."
                : "Organisation deactivated successfully.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private static OrganisationWriteData ToWriteData(OrganisationFormViewModel model) => new()
    {
        Name = model.Name,
        Code = model.Code,
        ContactName = model.ContactName,
        ContactEmail = model.ContactEmail,
        ContactPhone = model.ContactPhone,
        AddressLine1 = model.AddressLine1,
        AddressLine2 = model.AddressLine2,
        City = model.City,
        Region = model.Region,
        PostalCode = model.PostalCode,
        Country = model.Country,
        IsActive = model.IsActive
    };

    private static OrganisationFormViewModel ToFormModel(OrganisationDetails organisation) => new()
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
        IsActive = organisation.IsActive
    };

    private static OrganisationListItemViewModel ToListItem(OrganisationSummary organisation) => new()
    {
        Id = organisation.Id,
        Name = organisation.Name,
        Code = organisation.Code,
        ContactEmail = organisation.ContactEmail,
        ContactPhone = organisation.ContactPhone,
        IsActive = organisation.IsActive
    };

    private static OrganisationDetailsViewModel ToDetailsModel(OrganisationDetails organisation) => new()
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
}
