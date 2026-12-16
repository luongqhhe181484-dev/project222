using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SellerPlatform.Models;
using SellerPlatform.ViewModels;

namespace SellerPlatform.Services;

public class ProductService
{
    private const int PageSize = 20;
    private const long MaxImageBytes = 5 * 1024 * 1024;
    private static readonly string[] AllowedMimeTypes = ["image/jpeg", "image/png", "image/webp", "image/gif"];
    private static readonly int[] ValidAuctionDays = [1, 3, 5, 7, 10];

    // ── NV1: Anti-Off-eBay Policy — regex chặn liên hệ ngoài sàn ─────────────
    private static readonly (Regex Pattern, string Label)[] OffEbayPatterns =
    [
        (new Regex(@"\b0[3-9]\d{8}\b"),                                                              "số điện thoại"),
        (new Regex(@"\b(\+84|84)[3-9]\d{8}\b"),                                                      "số điện thoại"),
        (new Regex(@"[a-zA-Z0-9._%+\-]+@[a-zA-Z0-9.\-]+\.[a-zA-Z]{2,}", RegexOptions.IgnoreCase),   "địa chỉ email"),
        (new Regex(@"https?://|www\.",               RegexOptions.IgnoreCase),                        "đường link URL"),
        (new Regex(@"\b(facebook|zalo|instagram|tiktok|telegram|youtube|viber|twitter)\b",
                   RegexOptions.IgnoreCase),                                                          "tên mạng xã hội"),
        (new Regex(@"(?<![a-zA-Z0-9._%+\-])@[a-zA-Z0-9_]{3,}"),                                     "@username"),
    ];

    private readonly CloneEbayDbContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ProductService> _logger;

    public ProductService(CloneEbayDbContext db, IWebHostEnvironment env, ILogger<ProductService> logger)
    {
        _db = db;
        _env = env;
        _logger = logger;
    }

    // ── Danh sách sản phẩm (phân trang + tìm kiếm) ───────────────────────────
    public async Task<ProductListViewModel> GetListAsync(int sellerId, int page, string? search, string? statusFilter)
    {
        await AutoPublishScheduledAsync(sellerId);
        await AutoHideOutOfStockAsync(sellerId);
        await AutoRenewGoodTilCanceledAsync(sellerId);  // NV5

        var now = DateTime.UtcNow;
        var query = _db.Products
            .Include(p => p.Category)
            .Include(p => p.Inventories)
            .Include(p => p.Bids)
            .Where(p => p.SellerId == sellerId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title != null && p.Title.Contains(search));

        if (statusFilter == "hidden")
            query = query.Where(p => p.Title != null && p.Title.StartsWith("[ẨN] "));
        else if (statusFilter == "active")
            query = query.Where(p =>
                (p.Title == null || !p.Title.StartsWith("[ẨN] "))
                && !(p.IsAuction == true  && p.AuctionEndTime != null   && p.AuctionEndTime   < now)
                && !(p.IsAuction != true  && p.ListingExpiresAt != null && p.ListingExpiresAt < now));
        else if (statusFilter == "ended")   // NV5: Ended listings
            query = query.Where(p =>
                (p.IsAuction == true  && p.AuctionEndTime != null   && p.AuctionEndTime   < now)
             || (p.IsAuction != true  && p.ListingExpiresAt != null && p.ListingExpiresAt < now));

        var total = await query.CountAsync();
        var products = await query
            .OrderByDescending(p => p.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var productIds = products.Select(p => p.Id).ToList();

        var pendingOfferCounts = await _db.BestOffers
            .Where(o => o.ProductId != null && productIds.Contains(o.ProductId.Value) && o.Status == "Pending")
            .GroupBy(o => o.ProductId!.Value)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        // NV6: Số lượng đã bán (social proof "X đã bán")
        var quantitySoldMap = await _db.OrderItems
            .Where(oi => oi.ProductId != null && productIds.Contains(oi.ProductId.Value))
            .GroupBy(oi => oi.ProductId!.Value)
            .Select(g => new { g.Key, Total = g.Sum(x => x.Quantity ?? 0) })
            .ToDictionaryAsync(x => x.Key, x => x.Total);

        return new ProductListViewModel
        {
            Products = products.Select(p => new ProductItemViewModel
            {
                Id                 = p.Id,
                Title              = p.IsHidden ? p.Title!.Substring(5) : (p.Title ?? "(Chưa đặt tên)"),
                Price              = p.Price,
                FirstImageUrl      = GetFirstImage(p.Images),
                CategoryName       = p.Category?.Name,
                IsHidden           = p.IsHidden,
                IsScheduled        = p.IsScheduled,
                PublishAt          = p.PublishAt,
                StockQuantity      = p.Inventories.Sum(i => i.Quantity ?? 0),
                ListingType        = p.ListingType,
                PendingOffersCount = pendingOfferCounts.GetValueOrDefault(p.Id),
                CurrentBid         = p.IsAuction == true && p.Bids.Any() ? p.Bids.Max(b => b.Amount ?? 0) : null,
                AuctionEndTime     = p.AuctionEndTime,
                Condition          = p.Condition,
                ShippingType       = p.ShippingType,
                ReturnPolicy       = p.ReturnPolicy,
                AdRate             = p.AdRate,                    // NV2
                IsEnded            = p.IsEnded,                   // NV5
                ListingExpiresAt   = p.ListingExpiresAt,          // NV5
                QuantitySold       = quantitySoldMap.GetValueOrDefault(p.Id), // NV6
            }).ToList(),
            Page       = page,
            TotalPages = (int)Math.Ceiling(total / (double)PageSize),
            TotalCount = total,
            SearchTerm   = search,
            StatusFilter = statusFilter
        };
    }

    // ── NV5: Good 'Til Canceled — tự gia hạn 30 ngày khi còn hàng ────────────
    private async Task AutoRenewGoodTilCanceledAsync(int sellerId)
    {
        var now = DateTime.UtcNow;
        var expired = await _db.Products
            .Include(p => p.Inventories)
            .Where(p => p.SellerId == sellerId 
                     && p.IsAuction != true
                     && p.ListingExpiresAt.HasValue
                     && p.ListingExpiresAt.Value < now
                     && p.Title != null
                     && !p.Title.StartsWith("[ẨN] "))
            .ToListAsync();

        bool changed = false;
        foreach (var p in expired)
        {
            int stock = p.Inventories.Sum(i => i.Quantity ?? 0);
            if (stock > 0)
            {
                p.ListingExpiresAt = now.AddDays(30);
                changed = true;
            }
            // stock == 0 → item đã bị ẩn bởi AutoHideOutOfStockAsync → không renew
        }

        if (changed) await _db.SaveChangesAsync();
    }

    // ── Out-of-Stock Control: tự động ẩn khi hết hàng (eBay feature) ─────────
    private async Task AutoHideOutOfStockAsync(int sellerId)
    {
        var outOfStockProductIds = await _db.Inventories
            .Where(i => i.Product != null
                     && i.Product.SellerId == sellerId
                     && (i.Quantity ?? 0) <= 0)
            .Select(i => i.ProductId)
            .ToListAsync();

        if (outOfStockProductIds.Count == 0) return;

        await _db.Products
            .Where(p => outOfStockProductIds.Contains(p.Id)
                     && p.IsAuction != true          // không ẩn đấu giá
                     && p.Title != null
                     && !p.Title.StartsWith("[ẨN] "))
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Title, p => "[ẨN] " + p.Title));
    }

    // ── Tự động công bố tin hẹn lịch ──────────────────────────────────────────
    private async Task AutoPublishScheduledAsync(int sellerId)
    {
        var now = DateTime.UtcNow;
        await _db.Products
            .Where(p => p.SellerId == sellerId
                     && p.PublishAt.HasValue
                     && p.PublishAt.Value <= now
                     && p.Title != null && p.Title.StartsWith("[ẨN] "))
            .ExecuteUpdateAsync(s => s
                .SetProperty(p => p.Title, p => p.Title!.Substring(5))
                .SetProperty(p => p.PublishAt, (DateTime?)null));
    }

    // ── Form tạo sản phẩm ─────────────────────────────────────────────────────
    public async Task<ProductCreateViewModel> GetCreateFormAsync()
    {
        return new ProductCreateViewModel
        {
            Categories = await LoadCategoriesAsync()
        };
    }

    // ── Tạo sản phẩm mới ──────────────────────────────────────────────────────
    public async Task<(bool success, string? error)> CreateAsync(int sellerId, ProductCreateViewModel vm)
    {
        // NV1: Anti-Off-eBay Policy — chặn thông tin liên hệ ngoài sàn
        var policyError = CheckContentPolicy(vm.Title, vm.Description);
        if (policyError != null) return (false, policyError);

        // Validate eBay-specific business rules
        var validationError = ValidateListingRules(vm.ListingType, vm.Price, vm.StartPrice,
            vm.ReservePrice, vm.AuctionDurationDays, vm.MinOfferPercent, vm.AutoAcceptPercent,
            vm.ShippingType, vm.ShippingCost, vm.Quantity);
        if (validationError != null)
            return (false, validationError);

        var (imagePaths, uploadError) = await SaveImagesAsync(vm.Images);
        if (uploadError != null)
        {
            _logger.LogWarning("[Seller={SellerId}] Lỗi upload ảnh khi tạo sản phẩm: {Error}", sellerId, uploadError);
            return (false, uploadError);
        }

        bool isAuction   = vm.ListingType == "Auction";
        bool isBestOffer = vm.ListingType == "BestOffer";
        var  now         = DateTime.UtcNow;

        string title = vm.Title.Trim();
        DateTime? publishAt = null;
        if (vm.PublishAt.HasValue && vm.PublishAt.Value > now)
        {
            title     = "[ẨN] " + title;
            publishAt = vm.PublishAt;
        }

        DateTime? auctionEndTime  = isAuction ? now.AddDays(vm.AuctionDurationDays) : null;
        // NV5: Good 'Til Canceled — BuyItNow/BestOffer hết hạn sau 30 ngày, tự gia hạn khi còn hàng
        DateTime? listingExpiresAt = isAuction ? null : now.AddDays(30);

        var product = new Product
        {
            Title                   = title,
            Description             = vm.Description?.Trim(),
            Price                   = isAuction ? null : vm.Price,
            CategoryId              = vm.CategoryId,
            SellerId                = sellerId,
            Condition               = vm.Condition,
            IsAuction               = isAuction,
            AuctionEndTime          = auctionEndTime,
            AuctionDurationDays     = isAuction ? vm.AuctionDurationDays : null,
            StartPrice              = isAuction ? vm.StartPrice : null,
            ReservePrice            = isAuction ? vm.ReservePrice : null,
            AllowBestOffer          = isBestOffer,
            MinOfferPercent         = isBestOffer ? vm.MinOfferPercent : null,
            AutoAcceptPercent       = isBestOffer ? vm.AutoAcceptPercent : null,
            ShippingType            = vm.ShippingType,
            ShippingCost            = vm.ShippingType == "FlatRate" ? vm.ShippingCost : null,
            ReturnPolicy            = vm.ReturnPolicy,
            PublishAt               = publishAt,
            Images                  = imagePaths.Any() ? string.Join(";", imagePaths) : null,
            AdRate                  = vm.AdRate.HasValue && vm.AdRate.Value > 0 ? vm.AdRate : null, // NV2
            RequireImmediatePayment = isAuction ? null : vm.RequireImmediatePayment,                // NV4
            ListingExpiresAt        = listingExpiresAt,                                             // NV5
        };

        _db.Products.Add(product);

        try
        {
            await _db.SaveChangesAsync();

            // Tạo bản ghi Inventory ngay khi đăng sản phẩm
            if (!isAuction && vm.Quantity > 0)
            {
                _db.Inventories.Add(new Inventory
                {
                    ProductId   = product.Id,
                    Quantity    = vm.Quantity,
                    LastUpdated = DateTime.UtcNow
                });
                await _db.SaveChangesAsync();
            }

            _logger.LogInformation("[Seller={SellerId}] Đăng sản phẩm thành công: {Title} (Id={ProductId}, Type={ListingType})",
                sellerId, product.Title, product.Id, vm.ListingType);
            return (true, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[Seller={SellerId}] Lỗi khi lưu sản phẩm: {Message}", sellerId, ex.Message);
            return (false, "Đã xảy ra lỗi khi lưu sản phẩm. Vui lòng thử lại.");
        }
    }

    // ── Lấy sản phẩm để sửa ───────────────────────────────────────────────────
    public async Task<ProductEditViewModel?> GetForEditAsync(int productId, int sellerId)
    {
        var p = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.Inventories)
            .Include(p => p.Bids)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (p == null) return null;

        var bidCount = p.IsAuction == true ? p.Bids.Count : 0;
        var currentStock = p.Inventories.Sum(i => i.Quantity ?? 0);

        return new ProductEditViewModel
        {
            Id                      = p.Id,
            Title                   = p.IsHidden ? p.Title!.Substring(5) : (p.Title ?? string.Empty),
            Condition               = p.Condition ?? "New",
            Description             = p.Description,
            Price                   = p.Price ?? 0,
            CategoryId              = p.CategoryId,
            ListingType             = p.ListingType,
            StartPrice              = p.StartPrice,
            ReservePrice            = p.ReservePrice,
            AuctionDurationDays     = p.AuctionDurationDays ?? 7,
            AllowBestOffer          = p.AllowBestOffer ?? false,
            MinOfferPercent         = p.MinOfferPercent,
            AutoAcceptPercent       = p.AutoAcceptPercent,
            ShippingType            = p.ShippingType ?? "FreeShipping",
            ShippingCost            = p.ShippingCost,
            ReturnPolicy            = p.ReturnPolicy ?? "Returns30Days",
            PublishAt               = p.IsScheduled ? p.PublishAt : null,
            ExistingImageUrls       = ParseImages(p.Images),
            Quantity                = currentStock > 0 ? currentStock : 1,
            HasActiveBids           = bidCount > 0,
            ActiveBidCount          = bidCount,
            CurrentHighBid          = bidCount > 0 ? p.Bids.Max(b => b.Amount) : null,
            AdRate                  = p.AdRate,                                        // NV2
            RequireImmediatePayment = p.RequireImmediatePayment ?? true,               // NV4
            Categories              = await LoadCategoriesAsync()
        };
    }

    // ── Cập nhật sản phẩm ─────────────────────────────────────────────────────
    public async Task<(bool success, string? error)> UpdateAsync(int productId, int sellerId, ProductEditViewModel vm)
    {
        // NV1: Anti-Off-eBay Policy
        var policyError = CheckContentPolicy(vm.Title, vm.Description);
        if (policyError != null) return (false, policyError);

        var product = await _db.Products
            .Include(p => p.Bids)
            .Include(p => p.Inventories)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (product == null) return (false, "Sản phẩm không tồn tại hoặc bạn không có quyền sửa.");

        // eBay rule: không được thay đổi giá/loại đấu giá khi đã có bid
        bool hasBids = product.IsAuction == true && product.Bids.Any();
        if (hasBids)
        {
            bool priceChanged = vm.ListingType != product.ListingType
                || vm.StartPrice != product.StartPrice
                || vm.ReservePrice != product.ReservePrice
                || vm.AuctionDurationDays != (product.AuctionDurationDays ?? 7);

            if (priceChanged)
                return (false, "Không thể thay đổi giá hoặc loại đấu giá sau khi đã có người trả giá. Bạn chỉ có thể cập nhật tiêu đề, mô tả và ảnh.");
        }

        // Validate rules (chỉ validate nếu không có bid hoặc không phải auction)
        if (!hasBids)
        {
            var validationError = ValidateListingRules(vm.ListingType, vm.Price, vm.StartPrice,
                vm.ReservePrice, vm.AuctionDurationDays, vm.MinOfferPercent, vm.AutoAcceptPercent,
                vm.ShippingType, vm.ShippingCost, vm.Quantity);
            if (validationError != null)
                return (false, validationError);
        }

        bool isAuction   = vm.ListingType == "Auction";
        bool isBestOffer = vm.ListingType == "BestOffer";

        string newTitle = vm.Title.Trim();
        if (vm.PublishAt.HasValue && vm.PublishAt.Value > DateTime.UtcNow)
            newTitle = "[ẨN] " + newTitle;
        else if (product.IsHidden)
            newTitle = "[ẨN] " + newTitle;

        // Chỉ cập nhật AuctionEndTime nếu chưa có bid
        if (!hasBids)
        {
            product.IsAuction         = isAuction;
            product.AuctionEndTime    = isAuction ? DateTime.UtcNow.AddDays(vm.AuctionDurationDays) : null;
            product.AuctionDurationDays = isAuction ? vm.AuctionDurationDays : null;
            product.StartPrice        = isAuction ? vm.StartPrice : null;
            product.ReservePrice      = isAuction ? vm.ReservePrice : null;
            product.AllowBestOffer    = isBestOffer;
            product.MinOfferPercent   = isBestOffer ? vm.MinOfferPercent : null;
            product.AutoAcceptPercent = isBestOffer ? vm.AutoAcceptPercent : null;
            product.Price             = isAuction ? null : vm.Price;
        }

        // Luôn được cập nhật (kể cả khi có bid)
        product.Title                   = newTitle;
        product.Description             = vm.Description?.Trim();
        product.CategoryId              = vm.CategoryId;
        product.Condition               = vm.Condition;
        product.ShippingType            = vm.ShippingType;
        product.ShippingCost            = vm.ShippingType == "FlatRate" ? vm.ShippingCost : null;
        product.ReturnPolicy            = vm.ReturnPolicy;
        product.PublishAt               = vm.PublishAt.HasValue && vm.PublishAt.Value > DateTime.UtcNow ? vm.PublishAt : null;
        product.AdRate                  = vm.AdRate.HasValue && vm.AdRate.Value > 0 ? vm.AdRate : null; // NV2
        product.RequireImmediatePayment = product.IsAuction == true ? null : vm.RequireImmediatePayment; // NV4

        // Cập nhật ảnh
        if (vm.Images != null && vm.Images.Count > 0)
        {
            var (imagePaths, uploadError) = await SaveImagesAsync(vm.Images);
            if (uploadError != null)
            {
                _logger.LogWarning("[Seller={SellerId}] Lỗi upload ảnh khi sửa sản phẩm {Id}: {Error}", sellerId, productId, uploadError);
                return (false, uploadError);
            }
            product.Images = imagePaths.Any() ? string.Join(";", imagePaths) : null;
        }

        // Cập nhật tồn kho (chỉ cho BuyItNow/BestOffer)
        if (!isAuction && vm.Quantity > 0)
        {
            var inv = product.Inventories.FirstOrDefault();
            if (inv != null)
            {
                inv.Quantity    = vm.Quantity;
                inv.LastUpdated = DateTime.UtcNow;
            }
            else
            {
                _db.Inventories.Add(new Inventory
                {
                    ProductId   = productId,
                    Quantity    = vm.Quantity,
                    LastUpdated = DateTime.UtcNow
                });
            }
        }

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

    // ── Tạm ẩn / Hiện lại ─────────────────────────────────────────────────────
    public async Task<(bool success, string? error, bool isNowHidden)> ToggleHideAsync(int productId, int sellerId)
    {
        var product = await _db.Products
            .Include(p => p.Bids)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (product == null) return (false, "Sản phẩm không tồn tại.", false);

        // Không ẩn đấu giá đang có bid
        if (product.IsAuction == true && product.Bids.Any() && !product.IsHidden)
            return (false, "Không thể ẩn sản phẩm đấu giá đang có người trả giá.", false);

        if (product.IsHidden)
            product.Title = product.Title!.Substring(5);
        else
            product.Title = "[ẨN] " + product.Title;

        await _db.SaveChangesAsync();
        _logger.LogInformation("[Seller={SellerId}] {Action} sản phẩm Id={ProductId}", sellerId, product.IsHidden ? "Ẩn" : "Hiện", productId);
        return (true, null, product.IsHidden);
    }

    // ── Gỡ / Xóa sản phẩm ────────────────────────────────────────────────────
    public async Task<(bool success, string? error)> DeleteAsync(int productId, int sellerId)
    {
        var product = await _db.Products
            .Include(p => p.OrderItems)
            .Include(p => p.Inventories)
            .Include(p => p.Coupons)
            .Include(p => p.Reviews)
            .Include(p => p.Bids)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (product == null) return (false, "Sản phẩm không tồn tại hoặc bạn không có quyền xóa.");
        if (product.OrderItems.Any()) return (false, "Không thể xóa sản phẩm đã có đơn hàng. Hãy dùng tính năng Tạm ẩn.");

        // Không xóa đấu giá đang có bid
        if (product.IsAuction == true && product.Bids.Any())
            return (false, "Không thể gỡ sản phẩm đấu giá đang có người trả giá.");

        _db.Inventories.RemoveRange(product.Inventories);
        _db.Coupons.RemoveRange(product.Coupons);
        _db.Reviews.RemoveRange(product.Reviews);
        _db.Bids.RemoveRange(product.Bids);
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

    // ── NV1: Anti-Off-eBay Policy ─────────────────────────────────────────────
    private static string? CheckContentPolicy(string title, string? description)
    {
        var combined = title + " " + (description ?? string.Empty);
        foreach (var (pattern, label) in OffEbayPatterns)
        {
            if (pattern.IsMatch(combined))
                return $"Tiêu đề/mô tả không được chứa {label}. eBay cấm đưa thông tin liên hệ ngoài sàn (Anti-Off-eBay Policy).";
        }
        return null;
    }

    // ── NV5: Relist — đăng lại tin đã kết thúc ───────────────────────────────
    public async Task<(bool success, string? error, int newProductId)> RelistAsync(int productId, int sellerId)
    {
        var old = await _db.Products
            .Include(p => p.Inventories)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerId == sellerId);

        if (old == null) return (false, "Sản phẩm không tồn tại.", 0);
        if (!old.IsEnded) return (false, "Tin đăng chưa kết thúc, không cần đăng lại.", 0);

        bool isAuction = old.IsAuction == true;
        var  now       = DateTime.UtcNow;

        string cleanTitle = old.IsHidden ? old.Title!.Substring(5) : (old.Title ?? "(Chưa đặt tên)");

        var newProduct = new Product
        {
            Title                   = cleanTitle,
            Description             = old.Description,
            Price                   = old.Price,
            Images                  = old.Images,
            CategoryId              = old.CategoryId,
            SellerId                = sellerId,
            Condition               = old.Condition,
            IsAuction               = isAuction,
            AuctionEndTime          = isAuction ? now.AddDays(old.AuctionDurationDays ?? 7) : null,
            AuctionDurationDays     = old.AuctionDurationDays,
            StartPrice              = old.StartPrice,
            ReservePrice            = old.ReservePrice,
            AllowBestOffer          = old.AllowBestOffer,
            MinOfferPercent         = old.MinOfferPercent,
            AutoAcceptPercent       = old.AutoAcceptPercent,
            ShippingType            = old.ShippingType,
            ShippingCost            = old.ShippingCost,
            ReturnPolicy            = old.ReturnPolicy,
            AdRate                  = old.AdRate,
            RequireImmediatePayment = old.RequireImmediatePayment,
            ListingExpiresAt        = isAuction ? null : now.AddDays(30),
        };

        _db.Products.Add(newProduct);
        await _db.SaveChangesAsync();

        // Sao chép tồn kho cho BuyItNow/BestOffer
        if (!isAuction)
        {
            int oldStock = old.Inventories.Sum(i => i.Quantity ?? 0);
            if (oldStock > 0)
            {
                _db.Inventories.Add(new Inventory
                {
                    ProductId   = newProduct.Id,
                    Quantity    = oldStock,
                    LastUpdated = now
                });
                await _db.SaveChangesAsync();
            }
        }

        _logger.LogInformation("[Seller={SellerId}] Relist sản phẩm Id={OldId} → NewId={NewId}", sellerId, productId, newProduct.Id);
        return (true, null, newProduct.Id);
    }

    // ── eBay Business Rule Validation ─────────────────────────────────────────
    private static string? ValidateListingRules(
        string listingType, decimal? price, decimal? startPrice, decimal? reservePrice,
        int auctionDurationDays, int? minOfferPercent, int? autoAcceptPercent,
        string shippingType, decimal? shippingCost, int quantity)
    {
        switch (listingType)
        {
            case "BuyItNow":
            case "BestOffer":
                if (!price.HasValue || price.Value <= 0)
                    return "Vui lòng nhập giá bán hợp lệ.";
                if (quantity < 1)
                    return "Số lượng phải ít nhất là 1.";
                if (listingType == "BestOffer")
                {
                    if (minOfferPercent.HasValue && autoAcceptPercent.HasValue
                        && autoAcceptPercent.Value <= minOfferPercent.Value)
                        return "Ngưỡng tự động chấp nhận phải cao hơn ngưỡng tự động từ chối.";
                }
                break;

            case "Auction":
                if (!startPrice.HasValue || startPrice.Value <= 0)
                    return "Vui lòng nhập giá khởi điểm hợp lệ.";
                if (reservePrice.HasValue && reservePrice.Value <= startPrice.Value)
                    return "Giá sàn bí mật phải cao hơn giá khởi điểm.";
                if (!ValidAuctionDays.Contains(auctionDurationDays))
                    return "Thời lượng đấu giá phải là 1, 3, 5, 7 hoặc 10 ngày.";
                break;

            default:
                return "Hình thức bán không hợp lệ.";
        }

        if (shippingType == "FlatRate" && (!shippingCost.HasValue || shippingCost.Value <= 0))
            return "Vui lòng nhập phí vận chuyển cố định.";

        return null;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private async Task<List<SelectListItem>> LoadCategoriesAsync() =>
        await _db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();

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

            var ext      = Path.GetExtension(file.FileName).ToLower();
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
            ? []
            : [.. images.Split(';', StringSplitOptions.RemoveEmptyEntries)];
}
