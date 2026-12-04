using System.ComponentModel.DataAnnotations;

namespace SellerPlatform.Models;

public class StoreProfileViewModel
{
    public int StoreId { get; set; }
    public int SellerId { get; set; }
    public string? Username { get; set; }
    public string? Email { get; set; }
    public bool IsVerifiedSeller { get; set; }

    // Chỉ số hiển thị trên thẻ Hồ sơ Gian hàng
    public int TotalProducts { get; set; }
    public decimal AverageRating { get; set; }
    public int TotalReviews { get; set; }
    public decimal PositiveRate { get; set; }

    // Dữ liệu có thể chỉnh sửa
    [Required(ErrorMessage = "Vui lòng nhập tên Gian hàng.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Tên Gian hàng cần từ 3 đến 100 ký tự.")]
    public string StoreName { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Mô tả không vượt quá 1000 ký tự.")]
    public string? Description { get; set; }

    public string? CurrentAvatarUrl { get; set; }
    public string? CurrentBannerUrl { get; set; }

    public IFormFile? AvatarFile { get; set; }
    public IFormFile? BannerFile { get; set; }
    public bool RemoveBanner { get; set; }
    public bool RemoveAvatar { get; set; }

    // Thông tin liên hệ / kho hàng
    [StringLength(100)]
    public string? ContactName { get; set; }

    [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(100)]
    public string? Street { get; set; }

    [StringLength(50)]
    public string? City { get; set; }
}
