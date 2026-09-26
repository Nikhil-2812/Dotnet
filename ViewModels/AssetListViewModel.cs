namespace team_6_dotnet.ViewModels;

/// <summary>
/// List/search/filter screen for inventory assets.
/// Category and assignee are IDs plus optional display text supplied later by other modules.
/// </summary>
public class AssetListViewModel
{
    public string? Query { get; set; }

    public int? CategoryId { get; set; }

    public string? Status { get; set; }

    public string? Condition { get; set; }

    public int? AssigneeUserId { get; set; }

    public bool LowStockOnly { get; set; }

    public bool AvailableOnly { get; set; }

    public IList<CategoryOptionViewModel> Categories { get; set; } = new List<CategoryOptionViewModel>();

    public IList<AssetListItemViewModel> Items { get; set; } = new List<AssetListItemViewModel>();
}

/// <summary>
/// One row on the asset index screen.
/// </summary>
public class AssetListItemViewModel
{
    public int Id { get; set; }

    public string AssetTag { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int? CategoryId { get; set; }

    public string? CategoryName { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Condition { get; set; } = string.Empty;

    public int QuantityOnHand { get; set; }

    public string? Location { get; set; }

    public decimal? UnitCost { get; set; }

    public DateTime? WarrantyEndDate { get; set; }

    public bool IsAvailable { get; set; }

    public bool IsLowStock { get; set; }

    public string? RiskLevel { get; set; }

    public int? CurrentAssigneeUserId { get; set; }
}
