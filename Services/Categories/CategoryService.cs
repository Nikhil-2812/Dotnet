using team_6_dotnet.Models.Categories;
using team_6_dotnet.Services.Assets;

namespace team_6_dotnet.Services.Categories;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryPersistence _categoryPersistence;
    private readonly IInventoryPersistence _inventoryPersistence;

    public CategoryService(ICategoryPersistence categoryPersistence, IInventoryPersistence inventoryPersistence)
    {
        ArgumentNullException.ThrowIfNull(categoryPersistence);
        ArgumentNullException.ThrowIfNull(inventoryPersistence);
        _categoryPersistence = categoryPersistence;
        _inventoryPersistence = inventoryPersistence;
    }

    public async Task<IReadOnlyList<CategorySummary>> GetCategoriesAsync(
        bool includeInactive = true,
        CancellationToken cancellationToken = default)
    {
        var categories = await _categoryPersistence.GetCategoriesAsync(cancellationToken).ConfigureAwait(false);
        var assets = await _inventoryPersistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        var counts = assets
            .Where(asset => asset.CategoryId is not null)
            .GroupBy(asset => asset.CategoryId!.Value)
            .ToDictionary(group => group.Key, group => group.Count());

        return categories
            .Where(category => includeInactive || category.IsActive)
            .OrderBy(category => category.Name)
            .Select(category => ToSummary(category, counts.GetValueOrDefault(category.Id)))
            .ToList();
    }

    public async Task<CategoryDetails?> GetCategoryByIdAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var category = await _categoryPersistence.GetCategoryByIdAsync(categoryId, cancellationToken).ConfigureAwait(false);
        if (category is null)
        {
            return null;
        }

        var assets = await _inventoryPersistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        return new CategoryDetails
        {
            Id = category.Id,
            Name = category.Name,
            Description = category.Description,
            IsActive = category.IsActive,
            AssetCount = assets.Count(asset => asset.CategoryId == category.Id),
            CreatedAt = category.CreatedAt,
            UpdatedAt = category.UpdatedAt
        };
    }

    public async Task<int> CreateAsync(CategoryWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var name = NormalizeName(data.Name);
        await EnsureUniqueNameAsync(name, null, cancellationToken).ConfigureAwait(false);
        var now = DateTime.UtcNow;
        return await _categoryPersistence.AddCategoryAsync(new Category
        {
            Name = name,
            Description = NormalizeOptional(data.Description),
            IsActive = data.IsActive,
            CreatedAt = now,
            UpdatedAt = now
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateAsync(int categoryId, CategoryWriteData data, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(data);
        var category = await RequireCategoryAsync(categoryId, cancellationToken).ConfigureAwait(false);
        var name = NormalizeName(data.Name);
        await EnsureUniqueNameAsync(name, categoryId, cancellationToken).ConfigureAwait(false);
        category.Name = name;
        category.Description = NormalizeOptional(data.Description);
        category.IsActive = data.IsActive;
        category.UpdatedAt = DateTime.UtcNow;
        await _categoryPersistence.UpdateCategoryAsync(category, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeactivateAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var category = await RequireCategoryAsync(categoryId, cancellationToken).ConfigureAwait(false);
        category.IsActive = false;
        category.UpdatedAt = DateTime.UtcNow;
        await _categoryPersistence.UpdateCategoryAsync(category, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        _ = await RequireCategoryAsync(categoryId, cancellationToken).ConfigureAwait(false);
        var assets = await _inventoryPersistence.GetAssetsAsync(cancellationToken).ConfigureAwait(false);
        if (assets.Any(asset => asset.CategoryId == categoryId))
        {
            throw new InvalidOperationException("This category cannot be deleted because assets still use it. Deactivate it instead.");
        }

        await _categoryPersistence.DeleteCategoryAsync(categoryId, cancellationToken).ConfigureAwait(false);
    }

    private async Task<Category> RequireCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        return await _categoryPersistence.GetCategoryByIdAsync(categoryId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException($"Category {categoryId} was not found.");
    }

    private async Task EnsureUniqueNameAsync(string name, int? exceptCategoryId, CancellationToken cancellationToken)
    {
        var existing = await _categoryPersistence.GetCategoryByNameAsync(name, cancellationToken).ConfigureAwait(false);
        if (existing is not null && existing.Id != exceptCategoryId)
        {
            throw new InvalidOperationException($"Category name '{name}' is already in use.");
        }
    }

    private static string NormalizeName(string? name)
    {
        var normalized = name?.Trim() ?? string.Empty;
        return normalized.Length == 0
            ? throw new ArgumentException("Category name is required.", nameof(name))
            : normalized;
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }

    private static CategorySummary ToSummary(Category category, int assetCount) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        IsActive = category.IsActive,
        AssetCount = assetCount
    };
}
