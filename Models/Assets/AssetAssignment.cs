namespace team_6_dotnet.Models.Assets;

/// <summary>
/// Assignment of an asset to a user ID. Assignees are not User entities in this module.
/// </summary>
public class AssetAssignment
{
    public int Id { get; set; }

    public int AssetId { get; set; }

    /// <summary>User ID from the Users module (not yet present).</summary>
    public int AssigneeUserId { get; set; }

    /// <summary>User ID of the inventory actor performing the assignment.</summary>
    public int AssignedByUserId { get; set; }

    public DateTime AssignedAt { get; set; }

    public DateTime? ReturnedAt { get; set; }

    public DateTime? DueAt { get; set; }

    public string? Notes { get; set; }

    public Asset Asset { get; set; } = null!;
}
