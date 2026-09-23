namespace team_6_dotnet.ViewModels;

/// <summary>
/// Read-only dashboard snapshot. Category is an ID only; there is no Department series.
/// Status counts include every inventory status so a later layer can map Inactive.
/// </summary>
public class DashboardViewModel
{
    public int TotalAssets { get; set; }

    public int AvailableAssets { get; set; }

    public int AssignedAssets { get; set; }

    public IList<DashboardStatusCountViewModel> AssetsByStatus { get; set; } = new List<DashboardStatusCountViewModel>();

    public IList<DashboardCategoryCountViewModel> AssetsByCategoryId { get; set; } = new List<DashboardCategoryCountViewModel>();

    public IList<DashboardLocationCountViewModel> AssetsByLocation { get; set; } = new List<DashboardLocationCountViewModel>();

    public IList<DashboardMonthlyAdditionViewModel> MonthlyAssetAdditions { get; set; } = new List<DashboardMonthlyAdditionViewModel>();
}

/// <summary>
/// Asset row count for one <c>AssetStatus</c> name.
/// </summary>
public class DashboardStatusCountViewModel
{
    /// <summary>Available, Assigned, UnderMaintenance, Reserved, Retired, Lost.</summary>
    public string Status { get; set; } = string.Empty;

    public int Count { get; set; }
}

/// <summary>
/// Asset row count for a category foreign key. Names belong to the Categories module.
/// </summary>
public class DashboardCategoryCountViewModel
{
    public int? CategoryId { get; set; }

    public int Count { get; set; }
}

/// <summary>
/// Asset row count for a location string stored on Asset.
/// </summary>
public class DashboardLocationCountViewModel
{
    public string? Location { get; set; }

    public int Count { get; set; }
}

/// <summary>
/// Assets created in a calendar month, grouped from <c>Asset.CreatedAt</c>.
/// </summary>
public class DashboardMonthlyAdditionViewModel
{
    public int Year { get; set; }

    public int Month { get; set; }

    public int Count { get; set; }
}
