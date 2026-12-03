using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class ProductService : IProductService
{
    private readonly CloneEbayDbContext _db;
    private readonly ILogger<ProductService> _logger;

    private static readonly string[] AllowedMimes = ["image/jpeg", "image/png", "image/webp", "image/gif"];
    private const long MaxFileSize = 5 * 1024 * 1024; // 5 MB

    public ProductService(CloneEbayDbContext db, ILogger<ProductService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<ProductListRow>> GetSellerProductsAsync(int sellerId, string? search, int page, int pageSize)
    {
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Inventories)
            .Where(p => p.SellerId == sellerId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title!.Contains(search));

        return await query
            .OrderByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new ProductListRow
            {
                Id = p.Id,
                Title = p.Title,
                Price = p.Price,
                Stock = p.Inventories.Sum(i => i.Quantity) ?? 0,
                CategoryName = p.Category!.Name,
                FirstImage = p.Images != null ? p.Images.Split(';', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() : null,
                IsHidden = p.Title!.StartsWith("[ẨN] ")
            })
            .ToListAsync();
    }

    public async Task<int> CountSellerProductsAsync(int sellerId, string? search)
    {
        var query = _db.Products.Where(p => p.SellerId == sellerId);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title!.Contains(search));
        return await query.CountAsync();
    }

    public async Task<ProductViewModel?> GetForEditAsync(int productId, int sellerId)
    {
        var p = await _db.Products
            .Include(x => x.Inventories)
            .FirstOrDefaultAsync(x => x.Id == productId && x.SellerId == sellerId);
        if (p is null) return null;

        return new ProductViewModel
        {
            Id = p.Id,
            Title = p.IsHidden ? p.Title!.Substring(4) : p.Title ?? string.Empty,
            Description = p.Description,
            Price = p.Price ?? 0,
            Stock = p.Inventories.Sum(i => i.Quantity) ?? 0,
            CategoryId = p.CategoryId,
            IsAuction = p.IsAuction ?? false,
            AuctionEndTime = p.AuctionEndTime,
            ExistingImages = p.Images
        };
    }

    public async Task<int> CreateAsync(ProductViewModel vm, int sellerId, string uploadRoot)
    {
        var imagePaths = await SaveImagesAsync(vm.Images, uploadRoot);

        var product = new Product
        {
            Title = vm.Title,
            Description = vm.Description,
            Price = vm.Price,
            CategoryId = vm.CategoryId,
            SellerId = sellerId,
            IsAuction = vm.IsAuction,
            AuctionEndTime = vm.IsAuction ? vm.AuctionEndTime : null,
            Images = imagePaths.Count > 0 ? string.Join(";", imagePaths) : null
        };
        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        if (vm.Stock > 0)
        {
            _db.Inventories.Add(new Inventory
            {
                ProductId = product.Id,
                Quantity = vm.Stock,
                LastUpdated = DateTime.Now
            });
            await _db.SaveChangesAsync();
        }

        _logger.LogInformation("Seller {SellerId} đăng sản phẩm {ProductId}", sellerId, product.Id);
        return product.Id;
    }

    public async Task<bool> UpdateAsync(ProductViewModel vm, int sellerId, string uploadRoot)
    {
        var product = await _db.Products.Include(p => p.Inventories)
            .FirstOrDefaultAsync(p => p.Id == vm.Id && p.SellerId == sellerId);
        if (product is null) return false;

        var newImages = await SaveImagesAsync(vm.Images, uploadRoot);
        var allImages = new List<string>();
        if (!string.IsNullOrWhiteSpace(vm.ExistingImages))
            allImages.AddRange(vm.ExistingImages.Split(';', StringSplitOptions.RemoveEmptyEntries));
        allImages.AddRange(newImages);

        product.Title = product.IsHidden ? $"[ẨN] {vm.Title}" : vm.Title;
        product.Description = vm.Description;
        product.Price = vm.Price;
        product.CategoryId = vm.CategoryId;
        product.IsAuction = vm.IsAuction;
        product.AuctionEndTime = vm.IsAuction ? vm.AuctionEndTime : null;
        product.Images = allImages.Count > 0 ? string.Join(";", allImages) : null;

        var inv = product.Inventories.FirstOrDefault();
        if (inv is not null) { inv.Quantity = vm.Stock; inv.LastUpdated = DateTime.Now; }
        else if (vm.Stock > 0)
            _db.Inventories.Add(new Inventory { ProductId = product.Id, Quantity = vm.Stock, LastUpdated = DateTime.Now });

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ToggleHideAsync(int productId, int sellerId)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == productId && x.SellerId == sellerId);
        if (p is null) return false;
        p.Title = p.IsHidden ? p.Title!.Substring(4) : $"[ẨN] {p.Title}";
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int productId, int sellerId)
    {
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == productId && x.SellerId == sellerId);
        if (p is null) return false;
        _db.Products.Remove(p);
        await _db.SaveChangesAsync();
        _logger.LogInformation("Seller {SellerId} xóa sản phẩm {ProductId}", sellerId, productId);
        return true;
    }

    public async Task<List<Category>> GetCategoriesAsync() =>
        await _db.Categories.OrderBy(c => c.Name).ToListAsync();

    private static async Task<List<string>> SaveImagesAsync(List<IFormFile>? files, string uploadRoot)
    {
        var paths = new List<string>();
        if (files is null || files.Count == 0) return paths;

        var dir = Path.Combine(uploadRoot, "products");
        Directory.CreateDirectory(dir);

        foreach (var file in files.Take(5))
        {
            if (file.Length == 0 || file.Length > MaxFileSize) continue;
            if (!AllowedMimes.Contains(file.ContentType)) continue;

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" }.Contains(ext)) continue;

            var filename = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(dir, filename);
            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);
            paths.Add($"/uploads/products/{filename}");
        }
        return paths;
    }
}
