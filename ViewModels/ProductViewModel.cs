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
    public int StockQuantity { get; set; }
}

public class ProductCreateViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
    [StringLength(255, ErrorMessage = "Tên sản phẩm tối đa 255 ký tự")]
    [Display(Name = "Tên sản phẩm")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Mô tả sản phẩm")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá sản phẩm")]
    [Range(0, 99999999.99, ErrorMessage = "Giá không hợp lệ")]
    [Display(Name = "Giá bán (₫)")]
    public decimal Price { get; set; }

    [Display(Name = "Danh mục")]
    public int? CategoryId { get; set; }

    [Display(Name = "Ảnh sản phẩm")]
    public List<IFormFile>? Images { get; set; }

    public List<SelectListItem> Categories { get; set; } = new();
}

public class ProductEditViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
    [StringLength(255, ErrorMessage = "Tên sản phẩm tối đa 255 ký tự")]
    [Display(Name = "Tên sản phẩm")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Mô tả sản phẩm")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá sản phẩm")]
    [Range(0, 99999999.99, ErrorMessage = "Giá không hợp lệ")]
    [Display(Name = "Giá bán (₫)")]
    public decimal Price { get; set; }

    [Display(Name = "Danh mục")]
    public int? CategoryId { get; set; }

    [Display(Name = "Ảnh mới (thay thế ảnh cũ)")]
    public List<IFormFile>? Images { get; set; }

    public List<string> ExistingImageUrls { get; set; } = new();
    public List<SelectListItem> Categories { get; set; } = new();
}
