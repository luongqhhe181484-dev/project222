using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SellerPlatform.ViewModels;

public class CouponListViewModel
{
    public List<CouponItemViewModel> Coupons { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? StatusFilter { get; set; }
}

public class CouponItemViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public int? MaxUsage { get; set; }
    public string? ProductTitle { get; set; }
    public string CouponStatus => EndDate < DateTime.Now ? "expired"
        : StartDate > DateTime.Now ? "upcoming" : "active";
}

public class CouponCreateViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mã voucher")]
    [StringLength(50)]
    [Display(Name = "Mã voucher")]
    public string Code { get; set; } = string.Empty;

    [Required]
    [Range(1, 100, ErrorMessage = "Giảm giá từ 1% đến 100%")]
    [Display(Name = "Phần trăm giảm (%)")]
    public decimal DiscountPercent { get; set; }

    [Required]
    [Display(Name = "Ngày bắt đầu")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required]
    [Display(Name = "Ngày kết thúc")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(7);

    [Range(1, 99999, ErrorMessage = "Số lượt sử dụng từ 1 đến 99,999")]
    [Display(Name = "Giới hạn lượt dùng")]
    public int? MaxUsage { get; set; }

    [Display(Name = "Áp dụng cho sản phẩm")]
    public int? ProductId { get; set; }

    public List<SelectListItem> Products { get; set; } = new();
}

public class CouponValidateViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mã voucher")]
    [StringLength(50)]
    [Display(Name = "Mã voucher")]
    public string Code { get; set; } = string.Empty;

    [Display(Name = "Sản phẩm áp dụng")]
    public int? ProductId { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Giá trị đơn hàng không hợp lệ")]
    [Display(Name = "Giá trị đơn hàng (VNĐ)")]
    public decimal? OrderAmount { get; set; }

    public List<SelectListItem> Products { get; set; } = new();
    public CouponValidateResult? Result { get; set; }
}

public class CouponValidateResult
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Code { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public int? RemainingUsage { get; set; }
    public string? ProductTitle { get; set; }
    public DateTime? EndDate { get; set; }
}
