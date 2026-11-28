using Microsoft.EntityFrameworkCore;
using team_6_dotnet.Models.Assets;
using team_6_dotnet.Models.Categories;
using team_6_dotnet.Services.Assets;
using team_6_dotnet.Services.Categories;

namespace team_6_dotnet.Data;

public sealed class SqlInventoryPersistence : IInventoryPersistence, ICategoryPersistence
{
    private readonly ApplicationDbContext _dbContext;

    public SqlInventoryPersistence(ApplicationDbContext dbContext)
    {
        ArgumentNullException.ThrowIfNull(dbContext);
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Asset>> GetAssetsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Assets.AsNoTracking()
            .OrderBy(asset => asset.AssetTag)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<Asset?> GetAssetByIdAsync(int assetId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Assets.AsNoTracking()
            .FirstOrDefaultAsync(asset => asset.Id == assetId, cancellationToken);
    }

    public Task<Asset?> GetAssetByTagAsync(string assetTag, CancellationToken cancellationToken = default)
    {
        return _dbContext.Assets.AsNoTracking()
            .FirstOrDefaultAsync(asset => asset.AssetTag == assetTag, cancellationToken);
    }

    public async Task<int> AddAssetAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        _dbContext.Assets.Add(asset);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return asset.Id;
    }

    public async Task UpdateAssetAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        _dbContext.Assets.Update(asset);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AssetAssignment>> GetAssignmentsForAssetAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.AssetAssignments.AsNoTracking()
            .Where(assignment => assignment.AssetId == assetId)
            .OrderByDescending(assignment => assignment.AssignedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<AssetAssignment?> GetAssignmentByIdAsync(
        int assignmentId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.AssetAssignments.AsNoTracking()
            .FirstOrDefaultAsync(assignment => assignment.Id == assignmentId, cancellationToken);
    }

    public Task<AssetAssignment?> GetOpenAssignmentForAssetAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.AssetAssignments.AsNoTracking()
            .FirstOrDefaultAsync(
                assignment => assignment.AssetId == assetId && assignment.ReturnedAt == null,
                cancellationToken);
    }

    public async Task AddAssignmentAsync(
        AssetAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        _dbContext.AssetAssignments.Add(assignment);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task UpdateAssignmentAsync(
        AssetAssignment assignment,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        _dbContext.AssetAssignments.Update(assignment);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendLifecycleEventAsync(
        AssetLifecycleEvent lifecycleEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lifecycleEvent);
        _dbContext.AssetLifecycleEvents.Add(lifecycleEvent);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<AssetLifecycleEvent>> GetLifecycleEventsForAssetAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.AssetLifecycleEvents.AsNoTracking()
            .Where(lifecycleEvent => lifecycleEvent.AssetId == assetId)
            .OrderByDescending(lifecycleEvent => lifecycleEvent.OccurredAt)
            .ThenByDescending(lifecycleEvent => lifecycleEvent.Id)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<StockThreshold>> GetStockThresholdsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.StockThresholds.AsNoTracking()
            .OrderBy(threshold => threshold.AssetId)
            .ThenBy(threshold => threshold.CategoryId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories.AsNoTracking()
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public Task<Category?> GetCategoryByIdAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return _dbContext.Categories.AsNoTracking()
            .FirstOrDefaultAsync(category => category.Id == categoryId, cancellationToken);
    }

    public Task<Category?> GetCategoryByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return _dbContext.Categories.AsNoTracking()
            .FirstOrDefaultAsync(category => category.Name == name, cancellationToken);
    }

    public async Task<int> AddCategoryAsync(Category category, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return category.Id;
    }

    public async Task UpdateCategoryAsync(Category category, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        _dbContext.Categories.Update(category);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories
            .FirstOrDefaultAsync(candidate => candidate.Id == categoryId, cancellationToken)
            .ConfigureAwait(false);
        if (category is null)
        {
            return;
        }

        _dbContext.Categories.Remove(category);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
