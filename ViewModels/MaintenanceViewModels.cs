namespace team_6_dotnet.ViewModels;

public class MaintenanceListViewModel
{
    public IList<MaintenanceListItemViewModel> Items { get; set; } = new List<MaintenanceListItemViewModel>();
}

public class MaintenanceListItemViewModel
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public string AssetName { get; set; } = string.Empty;

    public string AssetTag { get; set; } = string.Empty;

    public DateTime ScheduledDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? AssignedTo { get; set; }

    public decimal? Cost { get; set; }
}

public class MaintenanceFormViewModel
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public DateTime ScheduledDate { get; set; } = DateTime.UtcNow.AddDays(7);

    public DateTime? CompletedDate { get; set; }

    public string Status { get; set; } = "Scheduled";

    public string Description { get; set; } = string.Empty;

    public string? AssignedTo { get; set; }

    public decimal? Cost { get; set; }

    public string? Notes { get; set; }

    public IList<AssetOptionViewModel> Assets { get; set; } = new List<AssetOptionViewModel>();
}

public class MaintenanceDetailsViewModel
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    public string AssetName { get; set; } = string.Empty;

    public string AssetTag { get; set; } = string.Empty;

    public DateTime ScheduledDate { get; set; }

    public DateTime? CompletedDate { get; set; }

    public string Status { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string? AssignedTo { get; set; }

    public decimal? Cost { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

public class AssetOptionViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string AssetTag { get; set; } = string.Empty;
}
