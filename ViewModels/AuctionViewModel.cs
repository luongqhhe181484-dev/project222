namespace SellerPlatform.ViewModels;

public class AuctionListViewModel
{
    public List<AuctionItemViewModel> Auctions { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
}

public class AuctionItemViewModel
{
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = "";
    public string? ProductImage { get; set; }
    public decimal StartPrice { get; set; }
    public decimal? ReservePrice { get; set; }
    public decimal? CurrentBid { get; set; }
    public string? CurrentWinnerName { get; set; }
    public int BidCount { get; set; }
    public DateTime? AuctionEndTime { get; set; }
    public bool IsActive { get; set; }
    public bool ReserveMet { get; set; }
}

public class AuctionBidViewModel
{
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = "";
    public decimal StartPrice { get; set; }
    public decimal? CurrentBid { get; set; }
    public decimal MinNextBid { get; set; }
    public DateTime? AuctionEndTime { get; set; }
    public List<BidHistoryRow> BidHistory { get; set; } = new();
    public bool IsActive { get; set; }
}

public class BidHistoryRow
{
    public string BidderName { get; set; } = "";
    public decimal Amount { get; set; }
    public bool IsProxy { get; set; }
    public DateTime? BidTime { get; set; }
}
