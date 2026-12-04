using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class ProductService
{
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private const int PageSize = 10;

    private readonly CloneEbayDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ProductService(CloneEbayDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<ProductListViewModel> GetListAsync(int sellerId, int page, string? search, int? categoryId, string? statusFilter)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Inventories)
            .Where(p => p.SellerId == sellerId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title != null && p.Title.Contains(search));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId);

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

        var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();

        return new ProductListViewModel
        {
            Products = products.Select(p => new ProductItemViewModel
            {
                Id = p.Id,
                Title = p.IsHidden ? p.Title!.Substring(5) : (p.Title ?? ""),
                Price = p.Price,
                FirstImageUrl = GetFirstImage(p.Images),
                CategoryName = p.Category?.Name,
                Stock = p.Inventories.Sum(i => i.Quantity ?? 0),
                IsHidden = p.IsHidden
            }).ToList(),
            Page = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount = total,
            SearchTerm = search,
            CategoryId = categoryId,
            StatusFilter = statusFilter,
            Categories = categories.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList()
        };
    }

    public async Task<ProductCreateViewModel> GetCreateFormAsync()
    {
        var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
        return new ProductCreateViewModel
        {
            Categories = categories.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList()
        };
    }

    public async Task<(bool success, string? error)> CreateAsync(int sellerId, ProductCreateViewModel vm)
    {
        if (vm.Images != null && vm.Images.Count > 5)
            return (false, "Tối đa 5 ảnh sản phẩm.");

        var imageUrls = new List<string>();
        if (vm.Images != null)
        {
            foreach (var file in vm.Images)
            {
                var result = await SaveImageAsync(file);
                if (result == null) return (false, "Ảnh không hợp lệ hoặc vượt quá 5MB.");
                imageUrls.Add(result);
            }
        }

        var product = new Product
        {
            Title = vm.Title,
            Description = vm.Description,
            Price = vm.Price,
            CategoryId = vm.CategoryId,
            SellerId = sellerId,
            Images = imageUrls.Count > 0 ? string.Join(";", imageUrls) : null,
            IsAuction = false
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        _db.Inventories.Add(new Inventory
        {
            ProductId = product.Id,
            Quantity = vm.Stock,
            LastUpdated = DateTime.Now
        });
        await _db.SaveChangesAsync();

        return (true, null);
    }

    public async Task<ProductEditViewModel?> GetEditAsync(int productId, int sellerId)
    {
        var product = await _db.Products
            .Include(p => p.Inventories)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (product == null) return null;

        var categories = await _db.Categories.OrderBy(c => c.Name).ToListAsync();
        var existingImages = ParseImages(product.Images);

        return new ProductEditViewModel
        {
            Id = product.Id,
            Title = product.IsHidden ? product.Title!.Substring(5) : (product.Title ?? ""),
            Description = product.Description,
            Price = product.Price ?? 0,
            CategoryId = product.CategoryId,
            Stock = product.Inventories.Sum(i => i.Quantity ?? 0),
            ExistingImages = existingImages,
            Categories = categories.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList()
        };
    }

    public async Task<(bool success, string? error)> UpdateAsync(int sellerId, ProductEditViewModel vm)
    {
        var product = await _db.Products
            .Include(p => p.Inventories)
            .FirstOrDefaultAsync(p => p.Id == vm.Id && p.SellerId == sellerId);

        if (product == null) return (false, "Không tìm thấy sản phẩm.");

        var prefix = product.IsHidden ? "[ẨN] " : "";
        product.Title = prefix + vm.Title;
        product.Description = vm.Description;
        product.Price = vm.Price;
        product.CategoryId = vm.CategoryId;

        if (vm.Images != null && vm.Images.Count > 0)
        {
            if (vm.Images.Count > 5) return (false, "Tối đa 5 ảnh sản phẩm.");
            var imageUrls = new List<string>();
            foreach (var file in vm.Images)
            {
                var result = await SaveImageAsync(file);
                if (result == null) return (false, "Ảnh không hợp lệ hoặc vượt quá 5MB.");
                imageUrls.Add(result);
            }
            if (!vm.KeepExistingImages)
                product.Images = string.Join(";", imageUrls);
            else
            {
                var existing = ParseImages(product.Images);
                existing.AddRange(imageUrls);
                product.Images = string.Join(";", existing.Take(5));
            }
        }

        var inventory = product.Inventories.FirstOrDefault();
        if (inventory != null)
        {
            inventory.Quantity = vm.Stock;
            inventory.LastUpdated = DateTime.Now;
        }
        else
        {
            _db.Inventories.Add(new Inventory { ProductId = product.Id, Quantity = vm.Stock, LastUpdated = DateTime.Now });
        }

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<bool> ToggleHideAsync(int productId, int sellerId)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);
        if (product == null || product.Title == null) return false;

        product.Title = product.IsHidden
            ? product.Title.Substring(5)
            : "[ẨN] " + product.Title;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int productId, int sellerId)
    {
        var product = await _db.Products
            .Include(p => p.Inventories)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (product == null) return false;

        _db.Inventories.RemoveRange(product.Inventories);
        _db.Products.Remove(product);
        await _db.SaveChangesAsync();
        return true;
    }

    private async Task<string?> SaveImageAsync(IFormFile file)
    {
        if (file.Length == 0 || file.Length > MaxImageBytes) return null;
        var ext = Path.GetExtension(file.FileName);
        if (!AllowedExtensions.Contains(ext)) return null;

        var folder = Path.Combine(_env.WebRootPath, "uploads", "products");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid()}{ext}";
        var path = Path.Combine(folder, fileName);
        await using var stream = new FileStream(path, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/products/{fileName}";
    }

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();

    private static List<string> ParseImages(string? images) =>
        string.IsNullOrEmpty(images) ? new() : images.Split(';').Where(s => !string.IsNullOrEmpty(s)).ToList();
}
