using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class ProductService
{
    private const int PageSize = 20;
    private const long MaxImageBytes = 5 * 1024 * 1024; // 5 MB
    private static readonly string[] AllowedMimeTypes = { "image/jpeg", "image/png", "image/webp", "image/gif" };

    private readonly CloneEbayDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ProductService> _logger;

    public ProductService(CloneEbayDbContext db, IWebHostEnvironment env, ILogger<ProductService> logger)
    {
        _db = db;
        _env = env;
        _logger = logger;
    }

    // ── Danh sách sản phẩm của seller (phân trang + tìm kiếm) ──────────────
    public async Task<ProductListViewModel> GetListAsync(int sellerId, int page, string? search, string? statusFilter)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Inventories)
            .Where(p => p.SellerId == sellerId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title != null && p.Title.Contains(search));

        if (statusFilter == "hidden")
            query = query.Where(p => p.Title != null && p.Title.StartsWith("[ẨN] "));
        else if (statusFilter == "active")
            query = query.Where(p => p.Title == null || !p.Title.StartsWith("[ẨN] "));

        var total = await query.CountAsync();
        var products = await query
            .OrderByDescending(p => p.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new ProductListViewModel
        {
            Products = products.Select(p => new ProductItemViewModel
            {
                Id = p.Id,
                Title = p.IsHidden ? p.Title!.Substring(5) : (p.Title ?? "(Chưa đặt tên)"),
                Price = p.Price,
                FirstImageUrl = GetFirstImage(p.Images),
                CategoryName = p.Category?.Name,
                IsHidden = p.IsHidden,
                StockQuantity = p.Inventories.Sum(i => i.Quantity ?? 0)
            }).ToList(),
            Page = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount = total,
            SearchTerm = search,
            StatusFilter = statusFilter
        };
    }

    // ── Form tạo sản phẩm (trả về danh sách danh mục) ──────────────────────
    public async Task<ProductCreateViewModel> GetCreateFormAsync()
    {
        return new ProductCreateViewModel
        {
            Categories = await LoadCategoriesAsync()
        };
    }

    // ── Tạo sản phẩm mới ──────────────────────────────────────────────────
    public async Task<(bool success, string? error)> CreateAsync(int sellerId, ProductCreateViewModel vm)
    {
        var (imagePaths, uploadError) = await SaveImagesAsync(vm.Images);
        if (uploadError != null)
        {
            _logger.LogWarning("[Seller={SellerId}] Lỗi upload ảnh khi tạo sản phẩm: {Error}", sellerId, uploadError);
            return (false, uploadError);
        }

        var product = new Product
        {
            Title = vm.Title.Trim(),
            Description = vm.Description?.Trim(),
            Price = vm.Price,
            CategoryId = vm.CategoryId,
            SellerId = sellerId,
            IsAuction = false,
            Images = imagePaths.Any() ? string.Join(";", imagePaths) : null
        };

        _db.Products.Add(product);
        try
        {
            await _db.SaveChangesAsync();
            _logger.LogInformation("[Seller={SellerId}] Đăng sản phẩm thành công: {Title} (Id={ProductId})", sellerId, product.Title, product.Id);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Seller={SellerId}] Lỗi khi lưu sản phẩm: {Message}", sellerId, ex.Message);
            return (false, "Đã xảy ra lỗi khi lưu sản phẩm. Vui lòng thử lại.");
        }
    }

    // ── Lấy sản phẩm để sửa ───────────────────────────────────────────────
    public async Task<ProductEditViewModel?> GetForEditAsync(int productId, int sellerId)
    {
        var p = await _db.Products
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (p == null) return null;

        return new ProductEditViewModel
        {
            Id = p.Id,
            Title = p.IsHidden ? p.Title!.Substring(5) : (p.Title ?? string.Empty),
            Description = p.Description,
            Price = p.Price ?? 0,
            CategoryId = p.CategoryId,
            ExistingImageUrls = ParseImages(p.Images),
            Categories = await LoadCategoriesAsync()
        };
    }

    // ── Cập nhật sản phẩm ─────────────────────────────────────────────────
    public async Task<(bool success, string? error)> UpdateAsync(int productId, int sellerId, ProductEditViewModel vm)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);
        if (product == null) return (false, "Sản phẩm không tồn tại hoặc bạn không có quyền sửa.");

        string newTitle = vm.Title.Trim();
        // Giữ nguyên trạng thái ẩn nếu đang ẩn
        if (product.IsHidden) newTitle = "[ẨN] " + newTitle;

        string? newImages = product.Images;
        if (vm.Images != null && vm.Images.Count > 0)
        {
            var (imagePaths, uploadError) = await SaveImagesAsync(vm.Images);
            if (uploadError != null)
            {
                _logger.LogWarning("[Seller={SellerId}] Lỗi upload ảnh khi sửa sản phẩm {Id}: {Error}", sellerId, productId, uploadError);
                return (false, uploadError);
            }
            newImages = imagePaths.Any() ? string.Join(";", imagePaths) : null;
        }

        product.Title = newTitle;
        product.Description = vm.Description?.Trim();
        product.Price = vm.Price;
        product.CategoryId = vm.CategoryId;
        product.Images = newImages;

        try
        {
            await _db.SaveChangesAsync();
            _logger.LogInformation("[Seller={SellerId}] Cập nhật sản phẩm thành công: Id={ProductId}", sellerId, productId);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Seller={SellerId}] Lỗi khi cập nhật sản phẩm {Id}: {Message}", sellerId, productId, ex.Message);
            return (false, "Đã xảy ra lỗi khi cập nhật. Vui lòng thử lại.");
        }
    }

    // ── Tạm ẩn / Hiện lại sản phẩm ────────────────────────────────────────
    public async Task<(bool success, string? error, bool isNowHidden)> ToggleHideAsync(int productId, int sellerId)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);
        if (product == null) return (false, "Sản phẩm không tồn tại.", false);

        if (product.IsHidden)
            product.Title = product.Title!.Substring(5); // bỏ "[ẨN] "
        else
            product.Title = "[ẨN] " + product.Title;

        await _db.SaveChangesAsync();
        _logger.LogInformation("[Seller={SellerId}] {Action} sản phẩm Id={ProductId}", sellerId, product.IsHidden ? "Ẩn" : "Hiện", productId);
        return (true, null, product.IsHidden);
    }

    // ── Gỡ / Xóa sản phẩm ─────────────────────────────────────────────────
    public async Task<(bool success, string? error)> DeleteAsync(int productId, int sellerId)
    {
        var product = await _db.Products
            .Include(p => p.OrderItems)
            .Include(p => p.Inventories)
            .Include(p => p.Coupons)
            .Include(p => p.Reviews)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (product == null) return (false, "Sản phẩm không tồn tại hoặc bạn không có quyền xóa.");

        if (product.OrderItems.Any())
            return (false, "Không thể xóa sản phẩm đã có đơn hàng. Hãy dùng tính năng Tạm ẩn.");

        _db.Inventories.RemoveRange(product.Inventories);
        _db.Coupons.RemoveRange(product.Coupons);
        _db.Reviews.RemoveRange(product.Reviews);
        _db.Products.Remove(product);

        try
        {
            await _db.SaveChangesAsync();
            _logger.LogInformation("[Seller={SellerId}] Xóa sản phẩm thành công: Id={ProductId}", sellerId, productId);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Seller={SellerId}] Lỗi khi xóa sản phẩm {Id}: {Message}", sellerId, productId, ex.Message);
            return (false, "Đã xảy ra lỗi khi xóa. Vui lòng thử lại.");
        }
    }

    // ── Helpers ───────────────────────────────────────────────────────────
    private async Task<List<SelectListItem>> LoadCategoriesAsync()
    {
        return await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();
    }

    private async Task<(List<string> paths, string? error)> SaveImagesAsync(List<IFormFile>? files)
    {
        var paths = new List<string>();
        if (files == null || files.Count == 0) return (paths, null);

        if (files.Count > 5) return (paths, "Chỉ được tải lên tối đa 5 ảnh.");

        var uploadDir = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(uploadDir);

        foreach (var file in files)
        {
            if (file.Length == 0) continue;
            if (file.Length > MaxImageBytes) return (paths, $"Ảnh \"{file.FileName}\" vượt quá 5MB.");
            if (!AllowedMimeTypes.Contains(file.ContentType.ToLower()))
                return (paths, $"Ảnh \"{file.FileName}\" không đúng định dạng (JPEG, PNG, WebP, GIF).");

            var ext = Path.GetExtension(file.FileName).ToLower();
            var fileName = $"{Guid.NewGuid()}{ext}";
            var filePath = Path.Combine(uploadDir, fileName);

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);
            paths.Add($"/uploads/products/{fileName}");
        }

        return (paths, null);
    }

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();

    private static List<string> ParseImages(string? images) =>
        string.IsNullOrEmpty(images)
            ? new List<string>()
            : images.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();
}
