using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SellerPlatform.ViewModels;

public class ProductListViewModel
{
    public List<ProductItemViewModel> Products { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? SearchTerm { get; set; }
    public string? StatusFilter { get; set; }
}

public class ProductItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal? Price { get; set; }
    public string? FirstImageUrl { get; set; }
    public string? CategoryName { get; set; }
    public bool IsHidden { get; set; }
    public bool IsScheduled { get; set; }
    public DateTime? PublishAt { get; set; }
    public int StockQuantity { get; set; }
    public string ListingType { get; set; } = "BuyItNow";
    public int PendingOffersCount { get; set; }
    public decimal? CurrentBid { get; set; }
    public DateTime? AuctionEndTime { get; set; }
    public string? Condition { get; set; }
    public string? ShippingType { get; set; }
    public string? ReturnPolicy { get; set; }
    // NV2
    public decimal? AdRate { get; set; }
    public bool IsPromoted => AdRate.HasValue && AdRate.Value > 0;
    // NV5
    public bool IsEnded { get; set; }
    public DateTime? ListingExpiresAt { get; set; }
    // NV6
    public int QuantitySold { get; set; }
}

// ── Shared condition/shipping/return options ──────────────────────────────────
public static class ListingOptions
{
    public static readonly List<SelectListItem> Conditions = new()
    {
        new("Mới (New)", "New"),
        new("Như mới (Like New)", "LikeNew"),
        new("Rất tốt (Very Good)", "VeryGood"),
        new("Tốt (Good)", "Good"),
        new("Chấp nhận được (Acceptable)", "Acceptable"),
        new("Hỏng / Lấy linh kiện (For Parts)", "ForParts"),
    };

    public static readonly List<SelectListItem> ShippingTypes = new()
    {
        new("Miễn phí vận chuyển", "FreeShipping"),
        new("Phí cố định (Flat Rate)", "FlatRate"),
        new("Nhận hàng trực tiếp (Local Pickup)", "LocalPickup"),
    };

    public static readonly List<SelectListItem> ReturnPolicies = new()
    {
        new("Không nhận trả hàng", "NoReturns"),
        new("Trả hàng trong 30 ngày", "Returns30Days"),
        new("Trả hàng trong 60 ngày", "Returns60Days"),
    };

    public static readonly List<SelectListItem> AuctionDurations = new()
    {
        new("1 ngày", "1"),
        new("3 ngày", "3"),
        new("5 ngày", "5"),
        new("7 ngày (mặc định)", "7"),
        new("10 ngày", "10"),
    };

    public static string ConditionLabel(string? condition) => condition switch
    {
        "New"        => "Mới",
        "LikeNew"    => "Như mới",
        "VeryGood"   => "Rất tốt",
        "Good"       => "Tốt",
        "Acceptable" => "Chấp nhận",
        "ForParts"   => "Lấy linh kiện",
        _            => "—"
    };

    public static string ShippingLabel(string? type) => type switch
    {
        "FreeShipping" => "Miễn phí",
        "FlatRate"     => "Phí cố định",
        "LocalPickup"  => "Nhận trực tiếp",
        _              => "—"
    };

    public static string ReturnLabel(string? policy) => policy switch
    {
        "NoReturns"      => "Không trả hàng",
        "Returns30Days"  => "30 ngày",
        "Returns60Days"  => "60 ngày",
        _                => "—"
    };
}

// ── Create ────────────────────────────────────────────────────────────────────
public class ProductCreateViewModel
{
    // --- Thông tin cơ bản ---
    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
    [StringLength(80, ErrorMessage = "Tên sản phẩm tối đa 80 ký tự (giống giới hạn eBay)")]
    [Display(Name = "Tên sản phẩm")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn tình trạng sản phẩm")]
    [Display(Name = "Tình trạng")]
    public string Condition { get; set; } = "New";

    [Display(Name = "Mô tả sản phẩm")]
    public string? Description { get; set; }

    [Display(Name = "Danh mục")]
    public int? CategoryId { get; set; }

    [Display(Name = "Ảnh sản phẩm")]
    public List<IFormFile>? Images { get; set; }

    // --- Hình thức bán ---
    [Display(Name = "Hình thức bán")]
    public string ListingType { get; set; } = "BuyItNow";

    // BuyItNow & BestOffer
    [Range(0.01, 99999999.99, ErrorMessage = "Giá không hợp lệ")]
    [Display(Name = "Giá bán (₫)")]
    public decimal? Price { get; set; }

    [Range(1, 999999, ErrorMessage = "Số lượng phải từ 1 trở lên")]
    [Display(Name = "Số lượng")]
    public int Quantity { get; set; } = 1;

    // BestOffer
    [Range(1, 99, ErrorMessage = "Phải từ 1–99%")]
    [Display(Name = "Tự động từ chối offer thấp hơn (%)")]
    public int? MinOfferPercent { get; set; }

    [Range(1, 100, ErrorMessage = "Phải từ 1–100%")]
    [Display(Name = "Tự động chấp nhận offer từ (%)")]
    public int? AutoAcceptPercent { get; set; }

    // Auction
    [Range(0, 99999999.99)]
    [Display(Name = "Giá khởi điểm (₫)")]
    public decimal? StartPrice { get; set; }

    [Range(0, 99999999.99)]
    [Display(Name = "Giá sàn bí mật (₫)")]
    public decimal? ReservePrice { get; set; }

    [Display(Name = "Thời lượng đấu giá")]
    public int AuctionDurationDays { get; set; } = 7;

    // --- Vận chuyển ---
    [Required(ErrorMessage = "Vui lòng chọn hình thức vận chuyển")]
    [Display(Name = "Vận chuyển")]
    public string ShippingType { get; set; } = "FreeShipping";

    [Range(0, 9999999.99)]
    [Display(Name = "Phí vận chuyển (₫)")]
    public decimal? ShippingCost { get; set; }

    // --- Chính sách trả hàng ---
    [Required(ErrorMessage = "Vui lòng chọn chính sách trả hàng")]
    [Display(Name = "Chính sách trả hàng")]
    public string ReturnPolicy { get; set; } = "Returns30Days";

    // --- Hẹn lịch đăng ---
    [Display(Name = "Hẹn lịch đăng bán")]
    public DateTime? PublishAt { get; set; }

    // --- NV2: Promoted Listings ---
    [Range(0, 20, ErrorMessage = "Ad rate phải từ 0–20%")]
    [Display(Name = "Tỷ lệ quảng cáo Ad rate (%)")]
    public decimal? AdRate { get; set; }

    // --- NV4: Immediate Payment (chỉ cho BuyItNow/BestOffer) ---
    [Display(Name = "Yêu cầu thanh toán ngay")]
    public bool RequireImmediatePayment { get; set; } = true;

    // Populated by service
    public List<SelectListItem> Categories { get; set; } = new();
}

// ── Edit ──────────────────────────────────────────────────────────────────────
public class ProductEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
    [StringLength(80, ErrorMessage = "Tên sản phẩm tối đa 80 ký tự")]
    [Display(Name = "Tên sản phẩm")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng chọn tình trạng sản phẩm")]
    [Display(Name = "Tình trạng")]
    public string Condition { get; set; } = "New";

    [Display(Name = "Mô tả sản phẩm")]
    public string? Description { get; set; }

    [Display(Name = "Danh mục")]
    public int? CategoryId { get; set; }

    [Display(Name = "Ảnh mới (thay thế ảnh cũ)")]
    public List<IFormFile>? Images { get; set; }

    public List<string> ExistingImageUrls { get; set; } = new();

    // --- Hình thức bán (khóa nếu đấu giá có bid) ---
    public string ListingType { get; set; } = "BuyItNow";
    public bool AllowBestOffer { get; set; }

    [Range(0.01, 99999999.99, ErrorMessage = "Giá không hợp lệ")]
    [Display(Name = "Giá bán (₫)")]
    public decimal? Price { get; set; }

    [Range(1, 999999)]
    [Display(Name = "Số lượng")]
    public int Quantity { get; set; } = 1;

    [Range(1, 99)]
    [Display(Name = "Tự động từ chối offer thấp hơn (%)")]
    public int? MinOfferPercent { get; set; }

    [Range(1, 100)]
    [Display(Name = "Tự động chấp nhận offer từ (%)")]
    public int? AutoAcceptPercent { get; set; }

    [Range(0, 99999999.99)]
    [Display(Name = "Giá khởi điểm (₫)")]
    public decimal? StartPrice { get; set; }

    [Range(0, 99999999.99)]
    [Display(Name = "Giá sàn bí mật (₫)")]
    public decimal? ReservePrice { get; set; }

    [Display(Name = "Thời lượng đấu giá")]
    public int AuctionDurationDays { get; set; } = 7;

    // --- Vận chuyển ---
    [Required(ErrorMessage = "Vui lòng chọn hình thức vận chuyển")]
    [Display(Name = "Vận chuyển")]
    public string ShippingType { get; set; } = "FreeShipping";

    [Range(0, 9999999.99)]
    [Display(Name = "Phí vận chuyển (₫)")]
    public decimal? ShippingCost { get; set; }

    // --- Chính sách trả hàng ---
    [Required(ErrorMessage = "Vui lòng chọn chính sách trả hàng")]
    [Display(Name = "Chính sách trả hàng")]
    public string ReturnPolicy { get; set; } = "Returns30Days";

    [Display(Name = "Hẹn lịch đăng bán")]
    public DateTime? PublishAt { get; set; }

    // --- NV2: Promoted Listings ---
    [Range(0, 20, ErrorMessage = "Ad rate phải từ 0–20%")]
    [Display(Name = "Tỷ lệ quảng cáo Ad rate (%)")]
    public decimal? AdRate { get; set; }

    // --- NV4: Immediate Payment ---
    [Display(Name = "Yêu cầu thanh toán ngay")]
    public bool RequireImmediatePayment { get; set; } = true;

    // Trạng thái đấu giá: hiển thị cảnh báo khóa chỉnh sửa
    public bool HasActiveBids { get; set; }
    public int ActiveBidCount { get; set; }
    public decimal? CurrentHighBid { get; set; }

    public List<SelectListItem> Categories { get; set; } = new();
}
