namespace team_6_dotnet.Services.Roles;

public static class PublicRegistrationRoleNames
{
    public const string InventoryExecutive = "Inventory Executive";
    public const string AssetManager = "Asset Manager";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            InventoryExecutive,
            AssetManager
        };
}
