using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class CouponService
{
    private const int PageSize = 10;
    private readonly CloneEbayDbContext _db;

    public CouponService(CloneEbayDbContext db) => _db = db;

    public async Task<CouponListViewModel> GetListAsync(int sellerId, int page, string? statusFilter)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var query = _db.Coupons
            .Include(c => c.Product)
            .Where(c => c.ProductId == null || sellerProductIds.Contains(c.ProductId.Value));

        var now = DateTime.Now;
        if (statusFilter == "active")
            query = query.Where(c => c.StartDate <= now && c.EndDate >= now);
        else if (statusFilter == "expired")
            query = query.Where(c => c.EndDate < now);
        else if (statusFilter == "upcoming")
            query = query.Where(c => c.StartDate > now);

        var total = await query.CountAsync();
        var coupons = await query
            .OrderByDescending(c => c.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new CouponListViewModel
        {
            Coupons = coupons.Select(c => new CouponItemViewModel
            {
                Id = c.Id,
                Code = c.Code ?? "",
                DiscountPercent = c.DiscountPercent ?? 0,
                StartDate = c.StartDate,
                EndDate = c.EndDate,
                MaxUsage = c.MaxUsage,
                ProductTitle = c.Product?.Title
            }).ToList(),
            Page = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount = total,
            StatusFilter = statusFilter
        };
    }

    public async Task<CouponCreateViewModel> GetCreateFormAsync(int sellerId)
    {
        var products = await _db.Products
            .Where(p => p.SellerId == sellerId && (p.Title == null || !p.Title.StartsWith("[ẨN] ")))
            .OrderBy(p => p.Title)
            .ToListAsync();

        return new CouponCreateViewModel
        {
            Products = products.Select(p => new SelectListItem(p.Title, p.Id.ToString())).ToList()
        };
    }

    public async Task<(bool success, string? error)> CreateAsync(int sellerId, CouponCreateViewModel vm)
    {
        if (vm.EndDate <= vm.StartDate)
            return (false, "Ngày kết thúc phải sau ngày bắt đầu.");

        var exists = await _db.Coupons.AnyAsync(c => c.Code == vm.Code);
        if (exists) return (false, "Mã voucher đã tồn tại.");

        if (vm.ProductId.HasValue)
        {
            var owns = await _db.Products.AnyAsync(p => p.Id == vm.ProductId && p.SellerId == sellerId);
            if (!owns) return (false, "Sản phẩm không hợp lệ.");
        }

        _db.Coupons.Add(new Coupon
        {
            Code = vm.Code,
            DiscountPercent = vm.DiscountPercent,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            MaxUsage = vm.MaxUsage,
            ProductId = vm.ProductId
        });

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<bool> DeleteAsync(int couponId, int sellerId)
    {
        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var coupon = await _db.Coupons
            .FirstOrDefaultAsync(c => c.Id == couponId &&
                (c.ProductId == null || sellerProductIds.Contains(c.ProductId.Value)));

        if (coupon == null) return false;

        _db.Coupons.Remove(coupon);
        await _db.SaveChangesAsync();
        return true;
    }
}
