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
        var normalizedCode = vm.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalizedCode))
            return (false, "Vui lòng nhập mã voucher hợp lệ.");

        if (vm.EndDate <= vm.StartDate)
            return (false, "Ngày kết thúc phải sau ngày bắt đầu.");

        var exists = await _db.Coupons.AnyAsync(c => c.Code == normalizedCode);
        if (exists) return (false, "Mã voucher đã tồn tại.");

        if (vm.ProductId.HasValue)
        {
            var owns = await _db.Products.AnyAsync(p => p.Id == vm.ProductId && p.SellerId == sellerId);
            if (!owns) return (false, "Sản phẩm không hợp lệ.");
        }

        _db.Coupons.Add(new Coupon
        {
            Code = normalizedCode,
            DiscountPercent = vm.DiscountPercent,
            StartDate = vm.StartDate,
            EndDate = vm.EndDate,
            MaxUsage = vm.MaxUsage,
            ProductId = vm.ProductId
        });

        await _db.SaveChangesAsync();
        return (true, null);
    }

    public async Task<CouponValidateViewModel> GetValidateFormAsync(int sellerId)
    {
        var products = await _db.Products
            .Where(p => p.SellerId == sellerId && (p.Title == null || !p.Title.StartsWith("[ẨN] ")))
            .OrderBy(p => p.Title)
            .ToListAsync();

        return new CouponValidateViewModel
        {
            Products = products.Select(p => new SelectListItem(p.Title, p.Id.ToString())).ToList()
        };
    }

    public async Task<CouponValidateResult> ValidateAsync(
        int sellerId, string? code, int? productId = null, decimal? orderAmount = null)
    {
        var normalizedCode = code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalizedCode))
            return InvalidResult("Vui lòng nhập mã voucher.");

        var sellerProductIds = await _db.Products
            .Where(p => p.SellerId == sellerId)
            .Select(p => p.Id)
            .ToListAsync();

        var coupon = await _db.Coupons
            .Include(c => c.Product)
            .FirstOrDefaultAsync(c => c.Code != null && c.Code.ToUpper() == normalizedCode &&
                (c.ProductId == null || sellerProductIds.Contains(c.ProductId.Value)));

        if (coupon == null)
            return InvalidResult($"Mã voucher \"{normalizedCode}\" không tồn tại hoặc không thuộc cửa hàng của bạn.");

        var now = DateTime.Now;
        if (coupon.StartDate.HasValue && coupon.StartDate.Value > now)
            return InvalidResult($"Voucher \"{coupon.Code}\" chưa đến thời gian áp dụng (bắt đầu từ {coupon.StartDate.Value:dd/MM/yyyy HH:mm}).");

        if (coupon.EndDate.HasValue && coupon.EndDate.Value < now)
            return InvalidResult($"Voucher \"{coupon.Code}\" đã hết hạn vào {coupon.EndDate.Value:dd/MM/yyyy HH:mm}.");

        if (coupon.MaxUsage.HasValue && coupon.MaxUsage.Value <= 0)
            return InvalidResult($"Voucher \"{coupon.Code}\" đã hết lượt sử dụng.");

        if (coupon.ProductId.HasValue)
        {
            if (!productId.HasValue || coupon.ProductId.Value != productId.Value)
            {
                var targetName = coupon.Product?.Title ?? $"ID #{coupon.ProductId.Value}";
                return InvalidResult($"Voucher \"{coupon.Code}\" chỉ áp dụng cho sản phẩm \"{targetName}\".");
            }
        }

        var discountPercent = coupon.DiscountPercent ?? 0;
        var amount = orderAmount.GetValueOrDefault(0);
        var discountAmount = amount > 0 ? Math.Round(amount * discountPercent / 100m, 0) : 0;
        var finalAmount = amount > 0 ? Math.Max(0, amount - discountAmount) : 0;

        return new CouponValidateResult
        {
            IsValid = true,
            Message = $"Voucher \"{coupon.Code}\" hợp lệ! Giảm {discountPercent:0.##}%.",
            Code = coupon.Code,
            DiscountPercent = discountPercent,
            DiscountAmount = discountAmount,
            FinalAmount = finalAmount,
            RemainingUsage = coupon.MaxUsage,
            ProductTitle = coupon.Product?.Title ?? "Tất cả sản phẩm",
            EndDate = coupon.EndDate
        };
    }

    /// <summary>
    /// Validate và áp dụng voucher an toàn khi có nhiều request đồng thời (atomic trừ MaxUsage).
    /// </summary>
    public async Task<CouponValidateResult> ApplyAsync(
        int sellerId, string? code, int? productId = null, decimal? orderAmount = null)
    {
        var result = await ValidateAsync(sellerId, code, productId, orderAmount);
        if (!result.IsValid) return result;

        var coupon = await _db.Coupons
            .FirstOrDefaultAsync(c => c.Code != null && c.Code.ToUpper() == result.Code!.ToUpper());

        if (coupon == null)
            return InvalidResult("Mã voucher không tồn tại.");

        if (coupon.MaxUsage.HasValue)
        {
            var affected = await _db.Coupons
                .Where(c => c.Id == coupon.Id && c.MaxUsage > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.MaxUsage, c => (c.MaxUsage ?? 0) - 1));

            if (affected == 0)
                return InvalidResult($"Voucher \"{coupon.Code}\" vừa hết lượt sử dụng.");

            result.RemainingUsage = (coupon.MaxUsage ?? 1) - 1;
        }

        result.Message = $"Đã áp dụng voucher \"{result.Code}\" thành công (giảm {result.DiscountPercent:0.##}%).";
        return result;
    }

    private static CouponValidateResult InvalidResult(string message) =>
        new() { IsValid = false, Message = message };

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
