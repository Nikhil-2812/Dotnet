using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Assets;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Maintenance;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize(Policy = PermissionCodes.MaintenanceView)]
public sealed class MaintenanceController : Controller
{
    private readonly IMaintenanceService _maintenanceService;
    private readonly IAssetService _assetService;

    public MaintenanceController(IMaintenanceService maintenanceService, IAssetService assetService)
    {
        ArgumentNullException.ThrowIfNull(maintenanceService);
        ArgumentNullException.ThrowIfNull(assetService);
        _maintenanceService = maintenanceService;
        _assetService = assetService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var records = await _maintenanceService.GetAllAsync(cancellationToken).ConfigureAwait(false);
        return View(new MaintenanceListViewModel
        {
            Items = records.Select(ToListItem).ToList()
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var record = await _maintenanceService.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (record is null)
        {
            return NotFound();
        }

        return View(ToDetailsModel(record));
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.MaintenanceManage)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        var model = await BuildFormModelAsync(cancellationToken).ConfigureAwait(false);
        return View(model);
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.MaintenanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MaintenanceFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(await BuildFormModelAsync(model, cancellationToken).ConfigureAwait(false));
        }

        try
        {
            var id = await _maintenanceService.CreateAsync(new MaintenanceWriteData
            {
                AssetId = model.AssetId,
                ScheduledDate = model.ScheduledDate,
                CompletedDate = model.CompletedDate,
                Status = model.Status,
                Description = model.Description,
                AssignedTo = model.AssignedTo,
                Cost = model.Cost,
                Notes = model.Notes
            }, cancellationToken).ConfigureAwait(false);

            TempData["SuccessMessage"] = "Maintenance record created.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await BuildFormModelAsync(model, cancellationToken).ConfigureAwait(false));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await BuildFormModelAsync(model, cancellationToken).ConfigureAwait(false));
        }
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.MaintenanceManage)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var record = await _maintenanceService.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (record is null)
        {
            return NotFound();
        }

        return View(await BuildFormModelAsync(FromSummary(record), cancellationToken).ConfigureAwait(false));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.MaintenanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, MaintenanceFormViewModel model, CancellationToken cancellationToken = default)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(await BuildFormModelAsync(model, cancellationToken).ConfigureAwait(false));
        }

        try
        {
            await _maintenanceService.UpdateAsync(id, new MaintenanceWriteData
            {
                AssetId = model.AssetId,
                ScheduledDate = model.ScheduledDate,
                CompletedDate = model.CompletedDate,
                Status = model.Status,
                Description = model.Description,
                AssignedTo = model.AssignedTo,
                Cost = model.Cost,
                Notes = model.Notes
            }, cancellationToken).ConfigureAwait(false);

            TempData["SuccessMessage"] = "Maintenance record updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await BuildFormModelAsync(model, cancellationToken).ConfigureAwait(false));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await BuildFormModelAsync(model, cancellationToken).ConfigureAwait(false));
        }
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.MaintenanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _maintenanceService.CompleteAsync(id, null, cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Maintenance marked as completed.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.MaintenanceManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _maintenanceService.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Maintenance record deleted.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    private async Task<MaintenanceFormViewModel> BuildFormModelAsync(CancellationToken cancellationToken)
    {
        return await BuildFormModelAsync(new MaintenanceFormViewModel(), cancellationToken).ConfigureAwait(false);
    }

    private async Task<MaintenanceFormViewModel> BuildFormModelAsync(MaintenanceFormViewModel model, CancellationToken cancellationToken)
    {
        var assets = await _assetService.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        model.Assets = assets
            .OrderBy(asset => asset.Name)
            .Select(asset => new AssetOptionViewModel
            {
                Id = asset.Id,
                Name = asset.Name,
                AssetTag = asset.AssetTag
            })
            .ToList();

        return model;
    }

    private static MaintenanceFormViewModel FromSummary(MaintenanceSummary record) => new()
    {
        Id = record.Id,
        AssetId = record.AssetId,
        ScheduledDate = record.ScheduledDate,
        CompletedDate = record.CompletedDate,
        Status = record.Status,
        Description = record.Description,
        AssignedTo = record.AssignedTo,
        Cost = record.Cost,
        Notes = record.Notes
    };

    private static MaintenanceListItemViewModel ToListItem(MaintenanceSummary record) => new()
    {
        Id = record.Id,
        AssetId = record.AssetId,
        AssetName = record.AssetName,
        AssetTag = record.AssetTag,
        ScheduledDate = record.ScheduledDate,
        CompletedDate = record.CompletedDate,
        Status = record.Status,
        Description = record.Description,
        AssignedTo = record.AssignedTo,
        Cost = record.Cost
    };

    private static MaintenanceDetailsViewModel ToDetailsModel(MaintenanceSummary record) => new()
    {
        Id = record.Id,
        AssetId = record.AssetId,
        AssetName = record.AssetName,
        AssetTag = record.AssetTag,
        ScheduledDate = record.ScheduledDate,
        CompletedDate = record.CompletedDate,
        Status = record.Status,
        Description = record.Description,
        AssignedTo = record.AssignedTo,
        Cost = record.Cost,
        Notes = record.Notes,
        CreatedAt = record.CreatedAt,
        UpdatedAt = record.UpdatedAt
    };
}
