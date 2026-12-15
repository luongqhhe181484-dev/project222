using System.ComponentModel.DataAnnotations;

namespace SellerPlatform.ViewModels;

public class InventoryListViewModel
{
    public List<InventoryItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? SearchTerm { get; set; }
    public string? StockFilter { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
}

public class InventoryItemViewModel
{
    public int InventoryId { get; set; }
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int Quantity { get; set; }
    public DateTime? LastUpdated { get; set; }
    public string StockStatus => Quantity == 0 ? "out" : Quantity < 5 ? "low" : "ok";
}

public class InventoryUpdateViewModel
{
    public int InventoryId { get; set; }
    public int ProductId { get; set; }
    public string ProductTitle { get; set; } = string.Empty;
    public int OriginalQuantity { get; set; }
    public long? LastUpdatedTicks { get; set; }

    [Required]
    [Range(0, 999999, ErrorMessage = "Số lượng phải từ 0 đến 999,999")]
    [Display(Name = "Số lượng tồn kho")]
    public int Quantity { get; set; }
}
