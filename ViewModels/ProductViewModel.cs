using System.ComponentModel.DataAnnotations;

namespace SellerPlatform.ViewModels;

public class ProductViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
    [StringLength(255, ErrorMessage = "Tên sản phẩm tối đa 255 ký tự")]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá")]
    [Range(0, 99999999.99, ErrorMessage = "Giá không hợp lệ")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Số lượng không được âm")]
    public int Stock { get; set; }

    public int? CategoryId { get; set; }

    public bool IsAuction { get; set; }

    public DateTime? AuctionEndTime { get; set; }

    // Ảnh hiện tại (phân cách bởi ';')
    public string? ExistingImages { get; set; }

    // Ảnh upload mới
    public List<IFormFile>? Images { get; set; }
}

public class ProductListRow
{
    public int Id { get; set; }
    public string? Title { get; set; }
    public decimal? Price { get; set; }
    public int Stock { get; set; }
    public string? CategoryName { get; set; }
    public string? FirstImage { get; set; }
    public bool IsHidden { get; set; }
}
