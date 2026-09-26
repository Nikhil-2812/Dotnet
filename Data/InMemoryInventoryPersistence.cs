using team_6_dotnet.Models.Assets;
using team_6_dotnet.Models.Categories;
using team_6_dotnet.Services.Assets;
using team_6_dotnet.Services.Categories;

namespace team_6_dotnet.Data;

/// <summary>
/// Host-level demo adapter for <see cref="IInventoryPersistence"/>.
/// Does not change the inventory contract; replace with the shared DbContext adapter when it exists.
/// </summary>
public sealed class InMemoryInventoryPersistence : IInventoryPersistence, ICategoryPersistence
{
    private readonly object _gate = new();
    private readonly List<Asset> _assets = new();
    private readonly List<AssetAssignment> _assignments = new();
    private readonly List<AssetLifecycleEvent> _lifecycleEvents = new();
    private readonly List<StockThreshold> _stockThresholds = new();
    private readonly List<Category> _categories = new();
    private int _nextAssetId = 1;
    private int _nextAssignmentId = 1;
    private int _nextLifecycleEventId = 1;
    private int _nextStockThresholdId = 1;
    private int _nextCategoryId = 1;

    public InMemoryInventoryPersistence()
    {
        SeedDemoCategories();
        SeedDemoAssets();
    }

    public Task<IReadOnlyList<Asset>> GetAssetsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Asset>>(_assets.ToList());
        }
    }

    public Task<Asset?> GetAssetByIdAsync(int assetId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_assets.FirstOrDefault(asset => asset.Id == assetId));
        }
    }

    public Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Category>>(_categories.ToList());
        }
    }

    public Task<Category?> GetCategoryByIdAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_categories.FirstOrDefault(category => category.Id == categoryId));
        }
    }

    public Task<Category?> GetCategoryByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_categories.FirstOrDefault(category =>
                string.Equals(category.Name, name, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public Task<int> AddCategoryAsync(Category category, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            category.Id = _nextCategoryId++;
            _categories.Add(category);
            return Task.FromResult(category.Id);
        }
    }

    public Task UpdateCategoryAsync(Category category, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _categories.FindIndex(item => item.Id == category.Id);
            if (index >= 0)
            {
                _categories[index] = category;
            }

            return Task.CompletedTask;
        }
    }

    public Task DeleteCategoryAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            _categories.RemoveAll(category => category.Id == categoryId);
            return Task.CompletedTask;
        }
    }

    public Task<Asset?> GetAssetByTagAsync(string assetTag, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_assets.FirstOrDefault(asset =>
                string.Equals(asset.AssetTag, assetTag, StringComparison.OrdinalIgnoreCase)));
        }
    }

    public Task<int> AddAssetAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            asset.Id = _nextAssetId++;
            _assets.Add(asset);
            return Task.FromResult(asset.Id);
        }
    }

    public Task UpdateAssetAsync(Asset asset, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _assets.FindIndex(item => item.Id == asset.Id);
            if (index >= 0)
            {
                _assets[index] = asset;
            }

            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<AssetAssignment>> GetAssignmentsForAssetAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<AssetAssignment>>(
                _assignments.Where(item => item.AssetId == assetId).ToList());
        }
    }

    public Task<AssetAssignment?> GetAssignmentByIdAsync(
        int assignmentId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_assignments.FirstOrDefault(item => item.Id == assignmentId));
        }
    }

    public Task<AssetAssignment?> GetOpenAssignmentForAssetAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult(_assignments.FirstOrDefault(item =>
                item.AssetId == assetId && item.ReturnedAt is null));
        }
    }

    public Task AddAssignmentAsync(AssetAssignment assignment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            assignment.Id = _nextAssignmentId++;
            _assignments.Add(assignment);
            return Task.CompletedTask;
        }
    }

    public Task UpdateAssignmentAsync(AssetAssignment assignment, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(assignment);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            var index = _assignments.FindIndex(item => item.Id == assignment.Id);
            if (index >= 0)
            {
                _assignments[index] = assignment;
            }

            return Task.CompletedTask;
        }
    }

    public Task AppendLifecycleEventAsync(
        AssetLifecycleEvent lifecycleEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lifecycleEvent);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            lifecycleEvent.Id = _nextLifecycleEventId++;
            _lifecycleEvents.Add(lifecycleEvent);
            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<AssetLifecycleEvent>> GetLifecycleEventsForAssetAsync(
        int assetId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<AssetLifecycleEvent>>(
                _lifecycleEvents.Where(item => item.AssetId == assetId).ToList());
        }
    }

    public Task<IReadOnlyList<StockThreshold>> GetStockThresholdsAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<StockThreshold>>(_stockThresholds.ToList());
        }
    }

    private void SeedDemoCategories()
    {
        void Add(Category category)
        {
            category.Id = _nextCategoryId++;
            _categories.Add(category);
        }

        Add(new Category
        {
            Name = "Computing Equipment",
            Description = "Laptops, monitors, and other computing equipment.",
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        Add(new Category
        {
            Name = "Cables & Accessories",
            Description = "Cables, adapters, and shared accessories.",
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        Add(new Category
        {
            Name = "Presentation Equipment",
            Description = "Projectors and presentation equipment.",
            CreatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }

    private void SeedDemoAssets()
    {
        void Add(Asset asset)
        {
            asset.Id = _nextAssetId++;
            _assets.Add(asset);
        }

        Add(new Asset
        {
            AssetTag = "AST-001",
            Name = "Laptop",
            CategoryId = 1,
            IsSerialized = true,
            QuantityOnHand = 1,
            Status = AssetStatus.Available,
            Condition = AssetCondition.Good,
            Location = "HQ",
            CreatedAt = new DateTime(2026, 1, 12, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 1, 12, 0, 0, 0, DateTimeKind.Utc)
        });
        var assignedMonitor = new Asset
        {
            AssetTag = "AST-002",
            Name = "Monitor",
            CategoryId = 1,
            IsSerialized = true,
            QuantityOnHand = 1,
            Status = AssetStatus.Assigned,
            Condition = AssetCondition.Excellent,
            Location = "HQ",
            CurrentAssigneeUserId = 2,
            CreatedAt = new DateTime(2026, 1, 20, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc)
        };
        Add(assignedMonitor);
        Add(new Asset
        {
            AssetTag = "AST-003",
            Name = "USB-C Cables",
            CategoryId = 2,
            IsSerialized = false,
            QuantityOnHand = 40,
            Status = AssetStatus.Available,
            Condition = AssetCondition.Good,
            Location = "Warehouse A",
            CreatedAt = new DateTime(2026, 3, 5, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 3, 5, 0, 0, 0, DateTimeKind.Utc)
        });
        Add(new Asset
        {
            AssetTag = "AST-004",
            Name = "Projector",
            CategoryId = 3,
            IsSerialized = true,
            QuantityOnHand = 1,
            Status = AssetStatus.UnderMaintenance,
            Condition = AssetCondition.Fair,
            Location = "Warehouse A",
            CreatedAt = new DateTime(2026, 3, 18, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        Add(new Asset
        {
            AssetTag = "AST-005",
            Name = "Office Chair",
            CategoryId = null,
            IsSerialized = false,
            QuantityOnHand = 8,
            Status = AssetStatus.Reserved,
            Condition = AssetCondition.Good,
            Location = null,
            CreatedAt = new DateTime(2026, 6, 8, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 6, 8, 0, 0, 0, DateTimeKind.Utc)
        });
        Add(new Asset
        {
            AssetTag = "AST-006",
            Name = "Old Desktop",
            CategoryId = 1,
            IsSerialized = true,
            QuantityOnHand = 0,
            Status = AssetStatus.Retired,
            Condition = AssetCondition.Poor,
            Location = "Warehouse B",
            CreatedAt = new DateTime(2025, 11, 4, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc)
        });
        Add(new Asset
        {
            AssetTag = "AST-007",
            Name = "Tablet",
            CategoryId = 1,
            IsSerialized = true,
            QuantityOnHand = 0,
            Status = AssetStatus.Lost,
            Condition = AssetCondition.Damaged,
            Location = "HQ",
            CreatedAt = new DateTime(2026, 6, 22, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt = new DateTime(2026, 8, 15, 0, 0, 0, DateTimeKind.Utc)
        });

        var assignedAt = assignedMonitor.UpdatedAt;
        var assignment = new AssetAssignment
        {
            Asset = assignedMonitor,
            AssetId = assignedMonitor.Id,
            AssigneeUserId = 2,
            AssignedByUserId = 1,
            AssignedAt = assignedAt
        };
        assignment.Id = _nextAssignmentId++;
        _assignments.Add(assignment);

        var lifecycleEvent = new AssetLifecycleEvent
        {
            Asset = assignedMonitor,
            AssetId = assignedMonitor.Id,
            FromStatus = AssetStatus.Available,
            ToStatus = AssetStatus.Assigned,
            Condition = assignedMonitor.Condition,
            ActorUserId = 1,
            OccurredAt = assignedAt,
            Reason = "Seeded development assignment."
        };
        lifecycleEvent.Id = _nextLifecycleEventId++;
        _lifecycleEvents.Add(lifecycleEvent);
    }
}
