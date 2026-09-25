namespace team_6_dotnet.Services.Categories;

public interface ICategoryService
{
    Task<IReadOnlyList<CategorySummary>> GetCategoriesAsync(
        bool includeInactive = true,
        CancellationToken cancellationToken = default);

    Task<CategoryDetails?> GetCategoryByIdAsync(
        int categoryId,
        CancellationToken cancellationToken = default);

    Task<int> CreateAsync(CategoryWriteData data, CancellationToken cancellationToken = default);

    Task UpdateAsync(int categoryId, CategoryWriteData data, CancellationToken cancellationToken = default);

    Task DeactivateAsync(int categoryId, CancellationToken cancellationToken = default);

    Task DeleteAsync(int categoryId, CancellationToken cancellationToken = default);
}

public class CategorySummary
{
    public int Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool IsActive { get; init; }

    public int AssetCount { get; init; }
}

public sealed class CategoryDetails : CategorySummary
{
    public DateTime CreatedAt { get; init; }

    public DateTime UpdatedAt { get; init; }
}

public sealed class CategoryWriteData
{
    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public bool IsActive { get; init; } = true;
}
