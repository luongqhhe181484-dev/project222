namespace SellerPlatform.ViewModels;

public class EscrowBalanceViewModel
{
    public decimal PendingBalance { get; set; }
    public decimal FrozenBalance { get; set; }
    public decimal AvailableBalance { get; set; }
    public List<EscrowTransactionRow> Transactions { get; set; } = new();
}

public class EscrowTransactionRow
{
    public int OrderId { get; set; }
    public decimal Amount { get; set; }
    public string ReleaseStatus { get; set; } = "";
    public DateTime? PaidAt { get; set; }
    public DateTime? HeldUntil { get; set; }
    public DateTime? ReleasedAt { get; set; }
    public string? OrderStatus { get; set; }
}
