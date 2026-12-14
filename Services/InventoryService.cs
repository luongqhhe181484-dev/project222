using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class InventoryService
{
    private const int PageSize = 15;
    private readonly CloneEbayDbContext _db;

    public InventoryService(CloneEbayDbContext db) => _db = db;

    public async Task<InventoryListViewModel> GetListAsync(int sellerId, int page, string? search, string? stockFilter)
    {
        var query = _db.Inventories
            .Include(i => i.Product)
            .Where(i => i.Product != null && i.Product.SellerId == sellerId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(i => i.Product!.Title != null && i.Product.Title.Contains(search));

        if (stockFilter == "low")
            query = query.Where(i => i.Quantity > 0 && i.Quantity < 5);
        else if (stockFilter == "out")
            query = query.Where(i => i.Quantity == 0);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(i => i.Quantity)
            .ThenBy(i => i.Product!.Title)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var lowStockCount = await _db.Inventories
            .Include(i => i.Product)
            .CountAsync(i => i.Product != null && i.Product.SellerId == sellerId && i.Quantity < 5 && i.Quantity > 0);

        var outOfStockCount = await _db.Inventories
            .Include(i => i.Product)
            .CountAsync(i => i.Product != null && i.Product.SellerId == sellerId && i.Quantity == 0);

        return new InventoryListViewModel
        {
            Items = items.Select(i => new InventoryItemViewModel
            {
                InventoryId = i.Id,
                ProductId = i.ProductId ?? 0,
                ProductTitle = i.Product?.Title ?? "",
                ImageUrl = GetFirstImage(i.Product?.Images),
                Quantity = i.Quantity ?? 0,
                LastUpdated = i.LastUpdated
            }).ToList(),
            Page = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount = total,
            SearchTerm = search,
            StockFilter = stockFilter,
            LowStockCount = lowStockCount,
            OutOfStockCount = outOfStockCount
        };
    }

    public async Task<InventoryUpdateViewModel?> GetUpdateAsync(int inventoryId, int sellerId)
    {
        var inv = await _db.Inventories
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Id == inventoryId && i.Product != null && i.Product.SellerId == sellerId);

        if (inv == null) return null;

        return new InventoryUpdateViewModel
        {
            InventoryId = inv.Id,
            ProductId = inv.ProductId ?? 0,
            ProductTitle = inv.Product?.Title ?? "",
            OriginalQuantity = inv.Quantity ?? 0,
            LastUpdatedTicks = inv.LastUpdated?.Ticks,
            Quantity = inv.Quantity ?? 0
        };
    }

    public async Task<(bool success, string? error, int currentQuantity, long? currentTicks)> UpdateQuantityAsync(
        int inventoryId, int sellerId, int quantity, int originalQuantity, long? lastUpdatedTicks)
    {
        var inv = await _db.Inventories
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Id == inventoryId && i.Product != null && i.Product.SellerId == sellerId);

        if (inv == null)
            return (false, "Không tìm thấy bản ghi tồn kho.", 0, null);

        var dbQuantity = inv.Quantity ?? 0;
        if (dbQuantity != originalQuantity || (lastUpdatedTicks.HasValue && inv.LastUpdated?.Ticks != lastUpdatedTicks.Value))
        {
            return (false,
                $"Dữ liệu tồn kho đã bị thay đổi bởi thao tác khác (số lượng hiện tại: {dbQuantity}). Vui lòng kiểm tra lại và lưu lần nữa.",
                dbQuantity,
                inv.LastUpdated?.Ticks);
        }

        _db.Entry(inv).Property(i => i.Quantity).OriginalValue = originalQuantity;
        inv.Quantity = quantity;
        inv.LastUpdated = DateTime.Now;

        try
        {
            await _db.SaveChangesAsync();

            // Out-of-Stock Control (eBay): tự động ẩn tin đăng khi hết hàng
            if (quantity == 0 && inv.Product != null && !inv.Product.IsAuction == true)
            {
                var product = await _db.Products.FindAsync(inv.ProductId);
                if (product != null && !product.IsHidden)
                {
                    product.Title = "[ẨN] " + product.Title;
                    await _db.SaveChangesAsync();
                }
            }

            return (true, null, quantity, inv.LastUpdated?.Ticks);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _db.Entry(inv).ReloadAsync();
            var latestQty = inv.Quantity ?? 0;
            return (false,
                $"Xung đột cập nhật tồn kho: dữ liệu vừa được thay đổi (số lượng hiện tại: {latestQty}). Vui lòng thử lại.",
                latestQty,
                inv.LastUpdated?.Ticks);
        }
    }

    /// <summary>
    /// Trừ tồn kho an toàn khi có nhiều request đồng thời (atomic SQL update, tránh âm kho).
    /// </summary>
    public async Task<bool> DeductStockAsync(int productId, int quantity)
    {
        if (quantity <= 0) return false;

        var affected = await _db.Inventories
            .Where(i => i.ProductId == productId && i.Quantity >= quantity)
            .ExecuteUpdateAsync(s => s
                .SetProperty(i => i.Quantity, i => (i.Quantity ?? 0) - quantity)
                .SetProperty(i => i.LastUpdated, DateTime.Now));

        if (affected > 0)
        {
            // Out-of-Stock Control: tự động ẩn tin đăng khi hết hàng
            var inv = await _db.Inventories.FirstOrDefaultAsync(i => i.ProductId == productId);
            if (inv?.Quantity == 0)
            {
                var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.IsAuction != true);
                if (product != null && !product.IsHidden)
                {
                    product.Title = "[ẨN] " + product.Title;
                    await _db.SaveChangesAsync();
                }
            }
        }

        return affected > 0;
    }

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();
}
