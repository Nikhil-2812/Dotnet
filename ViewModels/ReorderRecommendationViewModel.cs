namespace team_6_dotnet.ViewModels;

/// <summary>
/// Screen model for rule-based reorder recommendations.
/// Informational only; the UI must not trigger purchasing.
/// </summary>
public class ReorderRecommendationListViewModel
{
    public IList<ReorderRecommendationViewModel> Items { get; set; } = new List<ReorderRecommendationViewModel>();
}

/// <summary>
/// One recommended restock action with a transparent reason.
/// </summary>
public class ReorderRecommendationViewModel
{
    public int? AssetId { get; set; }

    public int? CategoryId { get; set; }

    public string DisplayName { get; set; } = string.Empty;

    public int QuantityOnHand { get; set; }

    public int LowStockThreshold { get; set; }

    public int SuggestedReorderQuantity { get; set; }

    public string Reason { get; set; } = string.Empty;
}
