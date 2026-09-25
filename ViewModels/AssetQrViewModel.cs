namespace team_6_dotnet.ViewModels;

public class AssetQrViewModel
{
    public int AssetId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string AssetTag { get; set; } = string.Empty;

    public string? CategoryName { get; set; }

    public string Status { get; set; } = string.Empty;

    public string? Location { get; set; }

    public string ScanUrl { get; set; } = string.Empty;

    public string QrSvg { get; set; } = string.Empty;
}
