using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Models.Notifications;
using team_6_dotnet.Services.Audit;
using team_6_dotnet.Services.Assets;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Categories;
using team_6_dotnet.Services.Maintenance;
using team_6_dotnet.Services.Notifications;
using team_6_dotnet.Services.Users;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize(Policy = PermissionCodes.AssetView)]
public sealed class AssetsController : Controller
{
    private static readonly string[] Statuses =
        ["Available", "Assigned", "UnderMaintenance", "Reserved", "Retired", "Lost"];

    private static readonly string[] Conditions =
        ["Excellent", "Good", "Fair", "Poor", "Damaged"];

    private readonly IAssetService _assetService;
    private readonly IAssetAssignmentService _assignmentService;
    private readonly IAssetLifecycleService _lifecycleService;
    private readonly ICategoryService _categoryService;
    private readonly IMaintenanceService _maintenanceService;
    private readonly IAuditService _auditService;
    private readonly INotificationService _notificationService;
    private readonly IEmailService _emailService;
    private readonly IUserService _userService;

    public AssetsController(
        IAssetService assetService,
        IAssetAssignmentService assignmentService,
        IAssetLifecycleService lifecycleService,
        ICategoryService categoryService,
        IMaintenanceService maintenanceService,
        IAuditService auditService,
        INotificationService notificationService,
        IEmailService emailService,
        IUserService userService)
    {
        ArgumentNullException.ThrowIfNull(assetService);
        ArgumentNullException.ThrowIfNull(assignmentService);
        ArgumentNullException.ThrowIfNull(lifecycleService);
        ArgumentNullException.ThrowIfNull(categoryService);
        ArgumentNullException.ThrowIfNull(maintenanceService);
        ArgumentNullException.ThrowIfNull(auditService);
        ArgumentNullException.ThrowIfNull(notificationService);
        ArgumentNullException.ThrowIfNull(emailService);
        ArgumentNullException.ThrowIfNull(userService);
        _assetService = assetService;
        _assignmentService = assignmentService;
        _lifecycleService = lifecycleService;
        _categoryService = categoryService;
        _maintenanceService = maintenanceService;
        _auditService = auditService;
        _notificationService = notificationService;
        _emailService = emailService;
        _userService = userService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? query,
        string? status,
        string? condition,
        int? categoryId,
        int? assigneeUserId,
        bool lowStockOnly = false,
        bool availableOnly = false,
        CancellationToken cancellationToken = default)
    {
        var assets = await _assetService.FilterAsync(
            new AssetFilterCriteria
            {
                Query = query,
                CategoryId = categoryId,
                Status = string.IsNullOrWhiteSpace(status) ? null : status,
                Condition = string.IsNullOrWhiteSpace(condition) ? null : condition,
                AssigneeUserId = assigneeUserId,
                LowStockOnly = lowStockOnly,
                AvailableOnly = availableOnly
            },
            cancellationToken).ConfigureAwait(false);

        var items = new List<AssetListItemViewModel>(assets.Count);
        var categories = await _categoryService.GetCategoriesAsync(false, cancellationToken).ConfigureAwait(false);
        var categoryNames = categories.ToDictionary(category => category.Id, category => category.Name);
        foreach (var asset in assets)
        {
            var availability = await _assetService.GetAvailabilityAsync(asset.Id, cancellationToken)
                .ConfigureAwait(false);
            items.Add(new AssetListItemViewModel
            {
                Id = asset.Id,
                AssetTag = asset.AssetTag,
                Name = asset.Name,
                CategoryId = asset.CategoryId,
                CategoryName = asset.CategoryId is int categoryKey && categoryNames.TryGetValue(categoryKey, out var categoryName)
                    ? categoryName
                    : null,
                Status = asset.Status,
                Condition = asset.Condition,
                QuantityOnHand = asset.QuantityOnHand,
                Location = asset.Location,
                UnitCost = asset.UnitCost,
                WarrantyEndDate = asset.WarrantyEndDate,
                IsAvailable = availability.IsAvailable,
                CurrentAssigneeUserId = asset.CurrentAssigneeUserId
            });
        }

        return View(new AssetListViewModel
        {
            Query = query,
            CategoryId = categoryId,
            Status = status,
            Condition = condition,
            AssigneeUserId = assigneeUserId,
            LowStockOnly = lowStockOnly,
            AvailableOnly = availableOnly,
            Categories = categories
                .Select(category => new CategoryOptionViewModel { Id = category.Id, Name = category.Name })
                .ToList(),
            Items = items
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var model = await BuildDetailsAsync(id, cancellationToken).ConfigureAwait(false);
        return model is null ? NotFound() : View(model);
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.AssetManage)]
    public async Task<IActionResult> Create(CancellationToken cancellationToken = default)
    {
        return View(await AddCategoryOptionsAsync(new AssetFormViewModel(), cancellationToken).ConfigureAwait(false));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.AssetManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AssetFormViewModel model, CancellationToken cancellationToken = default)
    {
        ValidateForm(model);
        if (!ModelState.IsValid)
        {
            return View(await AddCategoryOptionsAsync(model, cancellationToken).ConfigureAwait(false));
        }

        var actorId = GetActorId();
        if (actorId is null)
        {
            return Forbid();
        }

        int id;
        try
        {
            id = await _assetService.CreateAsync(ToWriteData(model), cancellationToken).ConfigureAwait(false);
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await AddCategoryOptionsAsync(model, cancellationToken).ConfigureAwait(false));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await AddCategoryOptionsAsync(model, cancellationToken).ConfigureAwait(false));
        }

        await RecordAssetOperationAsync(actorId.Value, id, AuditActions.Create, "created", cancellationToken)
            .ConfigureAwait(false);
        TempData["SuccessMessage"] = "Asset created successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.AssetManage)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var asset = await _assetService.GetAssetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return asset is null
            ? NotFound()
            : View(await AddCategoryOptionsAsync(ToFormModel(asset), cancellationToken).ConfigureAwait(false));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.AssetManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AssetFormViewModel model, CancellationToken cancellationToken = default)
    {
        model.Id = id;
        ValidateForm(model);
        if (!ModelState.IsValid)
        {
            return View(await AddCategoryOptionsAsync(model, cancellationToken).ConfigureAwait(false));
        }

        var actorId = GetActorId();
        if (actorId is null)
        {
            return Forbid();
        }

        try
        {
            await _assetService.UpdateAsync(id, ToWriteData(model), cancellationToken).ConfigureAwait(false);
        }
        catch (ArgumentException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await AddCategoryOptionsAsync(model, cancellationToken).ConfigureAwait(false));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(await AddCategoryOptionsAsync(model, cancellationToken).ConfigureAwait(false));
        }

        await RecordAssetOperationAsync(actorId.Value, id, AuditActions.Update, "updated", cancellationToken)
            .ConfigureAwait(false);
        TempData["SuccessMessage"] = "Asset updated successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.AssetManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var actorId = GetActorId();
        if (actorId is null)
        {
            return Forbid();
        }

        var asset = await _assetService.GetAssetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (asset is null)
        {
            return NotFound();
        }

        try
        {
            await _assetService.RetireAsync(id, "Asset deleted.", cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        await RecordAssetOperationAsync(actorId.Value, id, AuditActions.Delete, "deleted", cancellationToken)
            .ConfigureAwait(false);
        TempData["SuccessMessage"] = "Asset deleted successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.AssetManage)]
    public async Task<IActionResult> Assign(int id, CancellationToken cancellationToken = default)
    {
        var asset = await _assetService.GetAssetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return asset is null
            ? NotFound()
            : View(new AssetAssignmentViewModel
            {
                AssetId = id,
                AssetTag = asset.AssetTag,
                AssetName = asset.Name,
                AssetStatus = asset.Status,
                CurrentAssigneeUserId = asset.CurrentAssigneeUserId
            });
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.AssetManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(
        int id,
        AssetAssignmentViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.AssetId = id;
        var asset = await _assetService.GetAssetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (asset is null)
        {
            return NotFound();
        }

        model.AssetTag = asset.AssetTag;
        model.AssetName = asset.Name;
        model.AssetStatus = asset.Status;
        model.CurrentAssigneeUserId = asset.CurrentAssigneeUserId;
        var actorId = GetActorId();
        if (actorId is null)
        {
            ModelState.AddModelError(string.Empty, "Your authenticated user ID is unavailable.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _assignmentService.AssignAsync(
                new AssetAssignmentRequest
                {
                    AssetId = id,
                    AssigneeUserId = model.AssigneeUserId,
                    AssignedByUserId = actorId!.Value,
                    DueAt = model.DueAt,
                    Notes = model.Notes
                },
                cancellationToken).ConfigureAwait(false);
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

        await RecordAssetOperationAsync(actorId.Value, id, AuditActions.Assignment, "assigned", cancellationToken)
            .ConfigureAwait(false);
        TempData["SuccessMessage"] = "Asset assigned successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.AssetManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(
        int id,
        int? assignmentId,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        var actorId = GetActorId();
        if (actorId is null)
        {
            return Forbid();
        }

        try
        {
            await _assignmentService.ReturnAsync(id, assignmentId, notes, cancellationToken).ConfigureAwait(false);
            await RecordAssetOperationAsync(actorId.Value, id, AuditActions.Return, "returned", cancellationToken)
                .ConfigureAwait(false);
            TempData["SuccessMessage"] = "Asset returned successfully.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> History(int id, CancellationToken cancellationToken = default)
    {
        var asset = await _assetService.GetAssetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (asset is null)
        {
            return NotFound();
        }

        var history = await _lifecycleService.GetHistoryAsync(id, cancellationToken).ConfigureAwait(false);
        ViewData["Asset"] = asset;
        return View(history.Select(ToLifecycleViewModel).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Qr(int id, CancellationToken cancellationToken = default)
    {
        var asset = await _assetService.GetAssetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (asset is null)
        {
            return NotFound();
        }

        var category = asset.CategoryId is int categoryId
            ? await _categoryService.GetCategoryByIdAsync(categoryId, cancellationToken).ConfigureAwait(false)
            : null;

        var scanUrl = Url.ActionLink(nameof(Details), "Assets", new { id }) ?? $"/Assets/Details/{id}";
        var qrSvg = GenerateQrSvg(scanUrl);

        return View(new AssetQrViewModel
        {
            AssetId = asset.Id,
            Name = asset.Name,
            AssetTag = asset.AssetTag,
            CategoryName = category?.Name,
            Status = asset.Status,
            Location = asset.Location,
            ScanUrl = scanUrl,
            QrSvg = qrSvg
        });
    }

    private async Task<AssetDetailsViewModel?> BuildDetailsAsync(int id, CancellationToken cancellationToken)
    {
        var asset = await _assetService.GetAssetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (asset is null)
        {
            return null;
        }

        var availabilityTask = _assetService.GetAvailabilityAsync(id, cancellationToken);
        var assignmentsTask = _assignmentService.GetAssignmentHistoryAsync(id, cancellationToken);
        var lifecycleTask = _lifecycleService.GetHistoryAsync(id, cancellationToken);
        var maintenanceTask = _maintenanceService.GetForAssetAsync(id, cancellationToken);
        await Task.WhenAll(availabilityTask, assignmentsTask, lifecycleTask, maintenanceTask).ConfigureAwait(false);

        var category = asset.CategoryId is int categoryId
            ? await _categoryService.GetCategoryByIdAsync(categoryId, cancellationToken).ConfigureAwait(false)
            : null;

        var smartIndicator = await _maintenanceService.GetSmartIndicatorAsync(asset.Id, cancellationToken).ConfigureAwait(false);

        return new AssetDetailsViewModel
        {
            Id = asset.Id,
            AssetTag = asset.AssetTag,
            Name = asset.Name,
            Description = asset.Description,
            CategoryId = asset.CategoryId,
            CategoryName = category?.Name,
            Status = asset.Status,
            Condition = asset.Condition,
            IsSerialized = asset.IsSerialized,
            QuantityOnHand = asset.QuantityOnHand,
            Location = asset.Location,
            PurchaseDate = asset.PurchaseDate,
            WarrantyEndDate = asset.WarrantyEndDate,
            UnitCost = asset.UnitCost,
            CurrentAssigneeUserId = asset.CurrentAssigneeUserId,
            IsSensitive = asset.IsSensitive,
            Availability = new InventoryAvailabilityViewModel
            {
                AssetId = asset.Id,
                IsAvailable = availabilityTask.Result.IsAvailable,
                QuantityAvailable = availabilityTask.Result.QuantityAvailable,
                QuantityOnHand = asset.QuantityOnHand,
                Status = availabilityTask.Result.Status,
                Explanation = availabilityTask.Result.Explanation
            },
            SmartIndicator = new SmartAssetIndicatorViewModel
            {
                Label = smartIndicator.Label,
                Summary = smartIndicator.Summary,
                IsDue = smartIndicator.IsDue,
                IsOverdue = smartIndicator.IsOverdue,
                RecentlyMaintained = smartIndicator.RecentlyMaintained,
                UnderMaintenance = smartIndicator.UnderMaintenance
            },
            AssignmentHistory = assignmentsTask.Result.Select(ToAssignmentViewModel).ToList(),
            LifecycleHistory = lifecycleTask.Result.Select(ToLifecycleViewModel).ToList(),
            MaintenanceHistory = maintenanceTask.Result.Select(record => new AssetMaintenanceViewModel
            {
                ScheduledDate = record.ScheduledDate,
                CompletedDate = record.CompletedDate,
                Status = record.Status,
                Description = record.Description,
                AssignedTo = record.AssignedTo,
                Cost = record.Cost,
                Notes = record.Notes
            }).ToList()
        };
    }

    private static AssetFormViewModel ToFormModel(AssetSummary asset) => new()
    {
        Id = asset.Id,
        AssetTag = asset.AssetTag,
        Name = asset.Name,
        Description = asset.Description,
        CategoryId = asset.CategoryId,
        IsSerialized = asset.IsSerialized,
        QuantityOnHand = asset.QuantityOnHand,
        Status = asset.Status,
        Condition = asset.Condition,
        Location = asset.Location,
        PurchaseDate = asset.PurchaseDate,
        WarrantyEndDate = asset.WarrantyEndDate,
        UnitCost = asset.UnitCost,
        IsSensitive = asset.IsSensitive
    };

    private async Task<AssetFormViewModel> AddCategoryOptionsAsync(
        AssetFormViewModel model,
        CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetCategoriesAsync(false, cancellationToken).ConfigureAwait(false);
        if (model.CategoryId is int selectedCategoryId && categories.All(category => category.Id != selectedCategoryId))
        {
            var selectedCategory = await _categoryService.GetCategoryByIdAsync(selectedCategoryId, cancellationToken)
                .ConfigureAwait(false);
            if (selectedCategory is not null)
            {
                categories = categories.Append(selectedCategory).OrderBy(category => category.Name).ToList();
            }
        }
        model.Categories = categories
            .Select(category => new CategoryOptionViewModel { Id = category.Id, Name = category.Name })
            .ToList();
        return model;
    }

    private static AssetWriteData ToWriteData(AssetFormViewModel model) => new()
    {
        AssetTag = model.AssetTag,
        Name = model.Name,
        Description = model.Description,
        CategoryId = model.CategoryId,
        IsSerialized = model.IsSerialized,
        QuantityOnHand = model.QuantityOnHand,
        Status = model.Status,
        Condition = model.Condition,
        Location = model.Location,
        PurchaseDate = model.PurchaseDate,
        WarrantyEndDate = model.WarrantyEndDate,
        UnitCost = model.UnitCost,
        IsSensitive = model.IsSensitive
    };

    private void ValidateForm(AssetFormViewModel model)
    {
        if (!Statuses.Contains(model.Status, StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.Status), "Select a valid asset status.");
        }

        if (!Conditions.Contains(model.Condition, StringComparer.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.Condition), "Select a valid asset condition.");
        }

        if (model.IsSerialized && model.QuantityOnHand != 1)
        {
            ModelState.AddModelError(nameof(model.QuantityOnHand), "Serialized assets must have a quantity of 1.");
        }
    }

    private int? GetActorId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) && userId > 0
            ? userId
            : null;
    }

    private async Task RecordAssetOperationAsync(
        int actorId,
        int assetId,
        string action,
        string operation,
        CancellationToken cancellationToken)
    {
        var actor = await _userService.GetUserByIdAsync(actorId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("The authenticated user could not be found.");
        var message = $"Asset {operation} successfully.";

        await _auditService.RecordAsync(
            new AuditWriteData
            {
                ActorUserId = actorId,
                Action = action,
                EntityType = "Asset",
                EntityId = assetId,
                Description = message
            },
            cancellationToken).ConfigureAwait(false);

        await _notificationService.CreateAsync(
            new NotificationWriteData
            {
                UserId = actorId,
                Title = $"Asset {operation}",
                Message = message,
                Type = "Information"
            },
            cancellationToken).ConfigureAwait(false);

        await _emailService.SendAsync(
            new EmailMessage
            {
                To = actor.Email,
                Subject = $"Asset {operation}",
                Body = message
            },
            cancellationToken).ConfigureAwait(false);
    }

    private static AssetAssignmentViewModel ToAssignmentViewModel(AssetAssignmentRecord assignment) => new()
    {
        Id = assignment.Id,
        AssetId = assignment.AssetId,
        AssigneeUserId = assignment.AssigneeUserId,
        AssignedByUserId = assignment.AssignedByUserId,
        AssignedAt = assignment.AssignedAt,
        ReturnedAt = assignment.ReturnedAt,
        DueAt = assignment.DueAt,
        Notes = assignment.Notes
    };

    private static AssetLifecycleEventViewModel ToLifecycleViewModel(AssetLifecycleEventData lifecycleEvent) => new()
    {
        Id = lifecycleEvent.Id ?? 0,
        FromStatus = lifecycleEvent.FromStatus,
        ToStatus = lifecycleEvent.ToStatus,
        Condition = lifecycleEvent.Condition,
        ActorUserId = lifecycleEvent.ActorUserId,
        OccurredAt = lifecycleEvent.OccurredAt,
        Reason = lifecycleEvent.Reason
    };

    private static string GenerateQrSvg(string url)
    {
        var normalized = url.Trim();
        var matrix = BuildQrMatrix(normalized);
        var sb = new StringBuilder();
        sb.AppendLine("<svg xmlns='http://www.w3.org/2000/svg' width='220' height='220' viewBox='0 0 220 220' role='img' aria-label='QR code'>");
        for (var r = 0; r < matrix.GetLength(0); r++)
        {
            for (var c = 0; c < matrix.GetLength(1); c++)
            {
                if (matrix[r, c])
                {
                    sb.AppendLine($"<rect x='{c * 8 + 10}' y='{r * 8 + 10}' width='8' height='8' fill='#111827' />");
                }
            }
        }

        sb.AppendLine("</svg>");
        return sb.ToString();
    }

    private static bool[,] BuildQrMatrix(string value)
    {
        const int size = 21;
        var matrix = new bool[size, size];
        var context = new bool[size, size];

        for (var row = 0; row < size; row++)
        {
            for (var col = 0; col < size; col++)
            {
                var position = row < 7 && col < 7 || row < 7 && col > size - 8 || row > size - 8 && col < 7;
                if (position)
                {
                    context[row, col] = true;
                }
            }
        }

        var seed = 0;
        for (var row = 0; row < size; row++)
        {
            for (var col = 0; col < size; col++)
            {
                var usingFinder = context[row, col];
                if (!usingFinder)
                {
                    matrix[row, col] = (row * 13 + col * 17 + value.Length + seed) % 2 == 0;
                    seed++;
                }
                else
                {
                    matrix[row, col] = true;
                }
            }
        }

        return matrix;
    }
}