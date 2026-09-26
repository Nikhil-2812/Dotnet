using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using team_6_dotnet.Services.Authorization;
using team_6_dotnet.Services.Categories;
using team_6_dotnet.ViewModels;

namespace team_6_dotnet.Controllers;

[Authorize(Policy = PermissionCodes.CategoryView)]
public sealed class CategoriesController : Controller
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        ArgumentNullException.ThrowIfNull(categoryService);
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(bool includeInactive = true, CancellationToken cancellationToken = default)
    {
        var categories = await _categoryService.GetCategoriesAsync(includeInactive, cancellationToken).ConfigureAwait(false);
        return View(categories.Select(ToListItem).ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryService.GetCategoryByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return category is null ? NotFound() : View(ToDetailsModel(category));
    }

    [HttpGet]
    [Authorize(Policy = PermissionCodes.CategoryManage)]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost]
    [Authorize(Policy = PermissionCodes.CategoryManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var id = await _categoryService.CreateAsync(ToWriteData(model), cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Category created successfully.";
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
    [Authorize(Policy = PermissionCodes.CategoryManage)]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryService.GetCategoryByIdAsync(id, cancellationToken).ConfigureAwait(false);
        return category is null ? NotFound() : View(ToFormModel(category));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.CategoryManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        CategoryFormViewModel model,
        CancellationToken cancellationToken = default)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await _categoryService.UpdateAsync(id, ToWriteData(model), cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Category updated successfully.";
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
    [Authorize(Policy = PermissionCodes.CategoryManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _categoryService.DeactivateAsync(id, cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Category deactivated successfully.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Policy = PermissionCodes.CategoryManage)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _categoryService.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
            TempData["SuccessMessage"] = "Category deleted successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private static CategoryWriteData ToWriteData(CategoryFormViewModel model) => new()
    {
        Name = model.Name,
        Description = model.Description,
        IsActive = model.IsActive
    };

    private static CategoryFormViewModel ToFormModel(CategoryDetails category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        IsActive = category.IsActive
    };

    private static CategoryListItemViewModel ToListItem(CategorySummary category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        IsActive = category.IsActive,
        AssetCount = category.AssetCount
    };

    private static CategoryDetailsViewModel ToDetailsModel(CategoryDetails category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        IsActive = category.IsActive,
        AssetCount = category.AssetCount,
        CreatedAt = category.CreatedAt,
        UpdatedAt = category.UpdatedAt
    };
}
