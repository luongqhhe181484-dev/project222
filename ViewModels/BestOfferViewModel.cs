namespace SellerPlatform.ViewModels;

public class BestOfferListViewModel
{
    public List<BestOfferItemViewModel> Offers { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public int PendingCount { get; set; }
    public string? StatusFilter { get; set; }
}

public class BestOfferItemViewModel
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = "";
    public string? ProductImage { get; set; }
    public decimal ListedPrice { get; set; }
    public decimal OfferAmount { get; set; }
    public decimal OfferPercent { get; set; }
    public string BuyerName { get; set; } = "";
    public string? BuyerNote { get; set; }
    public string Status { get; set; } = "Pending";
    public decimal? CounterAmount { get; set; }
    public string? SellerNote { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsExpired { get; set; }
}

public class BestOfferRespondViewModel
{
    public int OfferId { get; set; }
    public string Action { get; set; } = ""; // "accept" | "decline" | "counter"
    public decimal? CounterAmount { get; set; }
    public string? Note { get; set; }
}
