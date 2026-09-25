using team_6_dotnet.Models.Categories;

namespace team_6_dotnet.Services.Categories;

public interface ICategoryPersistence
{
    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    Task<Category?> GetCategoryByIdAsync(int categoryId, CancellationToken cancellationToken = default);

    Task<Category?> GetCategoryByNameAsync(string name, CancellationToken cancellationToken = default);

    Task<int> AddCategoryAsync(Category category, CancellationToken cancellationToken = default);

    Task UpdateCategoryAsync(Category category, CancellationToken cancellationToken = default);

    Task DeleteCategoryAsync(int categoryId, CancellationToken cancellationToken = default);
}
