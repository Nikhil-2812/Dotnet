namespace team_6_dotnet.Models.Assets;

/// <summary>
/// Inventory lifecycle status. Contracts and ViewModels continue to use matching string names.
/// </summary>
public enum AssetStatus
{
    Available,
    Assigned,
    UnderMaintenance,
    Reserved,
    Retired,
    Lost
}
