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
            Quantity = inv.Quantity ?? 0
        };
    }

    public async Task<bool> UpdateQuantityAsync(int inventoryId, int sellerId, int quantity)
    {
        var inv = await _db.Inventories
            .Include(i => i.Product)
            .FirstOrDefaultAsync(i => i.Id == inventoryId && i.Product != null && i.Product.SellerId == sellerId);

        if (inv == null) return false;

        inv.Quantity = quantity;
        inv.LastUpdated = DateTime.Now;
        await _db.SaveChangesAsync();
        return true;
    }

    private static string? GetFirstImage(string? images) =>
        string.IsNullOrEmpty(images) ? null : images.Split(';').FirstOrDefault();
}
