namespace team_6_dotnet.ViewModels;

/// <summary>
/// Assign/return form and history row. Users are referenced by ID until the Users module exists.
/// </summary>
public class AssetAssignmentViewModel
{
    public int? Id { get; set; }

    public int AssetId { get; set; }

    public string? AssetTag { get; set; }

    public string? AssetName { get; set; }

    public int AssigneeUserId { get; set; }

    public int? AssignedByUserId { get; set; }

    public DateTime? AssignedAt { get; set; }

    public DateTime? ReturnedAt { get; set; }

    public DateTime? DueAt { get; set; }

    public string? Notes { get; set; }
}
