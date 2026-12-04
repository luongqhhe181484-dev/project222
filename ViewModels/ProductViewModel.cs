using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace SellerPlatform.ViewModels;

public class ProductListViewModel
{
    public List<ProductItemViewModel> Products { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
    public string? SearchTerm { get; set; }
    public int? CategoryId { get; set; }
    public string? StatusFilter { get; set; }
    public List<SelectListItem> Categories { get; set; } = new();
}

public class ProductItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal? Price { get; set; }
    public string? FirstImageUrl { get; set; }
    public string? CategoryName { get; set; }
    public int Stock { get; set; }
    public bool IsHidden { get; set; }
}

public class ProductCreateViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm")]
    [StringLength(255, ErrorMessage = "Tên không quá 255 ký tự")]
    [Display(Name = "Tên sản phẩm")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Mô tả")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá")]
    [Range(0, 99999999.99, ErrorMessage = "Giá không hợp lệ")]
    [Display(Name = "Giá bán (₫)")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn danh mục")]
    [Display(Name = "Danh mục")]
    public int? CategoryId { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Số lượng không được âm")]
    [Display(Name = "Số lượng tồn kho")]
    public int Stock { get; set; }

    [Display(Name = "Ảnh sản phẩm (tối đa 5 ảnh, mỗi ảnh ≤ 5MB)")]
    public List<IFormFile>? Images { get; set; }

    public List<SelectListItem> Categories { get; set; } = new();
}

public class ProductEditViewModel : ProductCreateViewModel
{
    public int Id { get; set; }
    public List<string> ExistingImages { get; set; } = new();
    public bool KeepExistingImages { get; set; } = true;
}
