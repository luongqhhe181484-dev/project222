# Báo Cáo Thành Viên 2 — Đỗ Tiến Tài

> **MSSV:** HE181416  
> **GitHub:** taido12358  
> **Module:** Product Management  
> **Commits:** 44 commits  
> **Ngày cập nhật:** 2026-12-16

---

## 1. Tóm Tắt Đóng Góp

Phụ trách toàn bộ module **Product Management** — xương sống của nền tảng bán hàng. Implement 6 nghiệp vụ eBay thực tế ngoài CRUD cơ bản.

---

## 2. Danh Sách Commits Quan Trọng

| Commit | Nội dung |
|--------|----------|
| `fb13f2c` | fix(TV2): sync Product.Title NVARCHAR(80) across Model + DB |
| `196ee08` | TV2: add validation summary NV1 Anti-Off-eBay |
| `0b6029c` | TV2+TV4 integration: wire RequireImmediatePayment → OrderFulfillment |
| `a841f5a` | feat(TV2): implement 5 remaining eBay business features |
| *(trước đó)* | Product CRUD, BestOffer, Auction, NV1–NV3 cơ bản |

---

## 3. Chi Tiết Nghiệp Vụ Đã Implement

### 3.1 CRUD Sản Phẩm

**Tạo sản phẩm** (`ProductService.CreateAsync`):
- Validate tất cả trường trước khi lưu
- Upload ảnh: validate MIME type (jpg/png/webp/gif), giới hạn 5MB/file
- Tự tạo bản ghi `Inventory` với số lượng từ form
- Gắn `listingExpiresAt = UtcNow + 30 ngày` (Good 'Til Canceled)
- Block tạo nếu `ReservePrice ≤ StartPrice` (đấu giá)
- Block tạo nếu `AutoAccept ≤ AutoDecline` (BestOffer)

**Sửa sản phẩm** (`ProductService.UpdateAsync`):
- Block sửa giá/loại khi đấu giá có active bids
- Cho phép sửa shipping, return policy, ảnh, mô tả
- Validate `AutoAccept > AutoDecline` nếu BestOffer

**Ẩn/Hiện** (`ToggleHideAsync`):
- Block ẩn khi đấu giá đang có bids
- Thêm prefix `[ẨN] ` vào Title (soft delete)

**Xóa** (`DeleteAsync`):
- Block xóa khi đấu giá đang có bids

### 3.2 Nghiệp Vụ eBay

#### NV1 — Anti-Off-eBay Policy
```csharp
// 6 pattern regex trong ProductService.CheckContentPolicy()
(new Regex(@"\b0[3-9]\d{8}\b"),                    "số điện thoại"),
(new Regex(@"\b(\+84|84)[3-9]\d{8}\b"),            "số điện thoại"),
(new Regex(@"[a-zA-Z0-9._%+\-]+@[...]+\.[a-zA-Z]{2,}"), "địa chỉ email"),
(new Regex(@"https?://|www\.", IgnoreCase),         "đường link URL"),
(new Regex(@"\b(facebook|zalo|...)\b", IgnoreCase), "tên mạng xã hội"),
(new Regex(@"(?<![...])@[a-zA-Z0-9_]{3,}"),        "@username"),
```
Áp dụng cho cả `Title` và `Description` khi tạo/sửa sản phẩm.

#### NV2 — Promoted Listings
- Cột `adRate DECIMAL(5,2)` trong bảng Product
- Form input: slider 0–20%
- Hiển thị badge `"Promoted X%"` trong Product Index
- Validation: `[Range(0, 20)]`

#### NV3 — Shipping
- 3 loại: `FreeShipping` / `FlatRate` / `LocalPickup`
- `ShippingCost` chỉ hiển thị khi chọn FlatRate
- Required validation trên cả Create và Edit form

#### NV4 — Immediate Payment (tích hợp với TV4)
- Cột `requireImmediatePayment BIT`
- Toggle checkbox trên form (mặc định = true)
- Khi `requireImmediatePayment = false` → `OrderService` tạo đơn với status `AwaitingPayment`
- Tích hợp trực tiếp vào `OrderFulfillment.cs` của TV4

#### NV5 — Listing Duration / Good 'Til Canceled
- Cột `listingExpiresAt DATETIME`
- Khi tạo BuyItNow/BestOffer: `listingExpiresAt = UtcNow + 30 ngày`
- `AutoRenewGoodTilCanceledAsync`: gia hạn tự động khi còn hàng và sắp hết hạn (≤ 2 ngày)
- Tab **"Đã kết thúc"** trong Product Index
- Action **Relist**: sao chép sản phẩm cũ, đặt `listingExpiresAt` mới

#### NV6 — QuantitySold
```csharp
// Tính số lượng đã bán từ OrderItems
var soldMap = await _db.OrderItems
    .Where(oi => productIds.Contains(oi.ProductId ?? 0))
    .GroupBy(oi => oi.ProductId!.Value)
    .Select(g => new { g.Key, Sold = g.Sum(oi => oi.Quantity ?? 0) })
    .ToDictionaryAsync(g => g.Key, g => g.Sold);
```
Hiển thị `"X đã bán"` cạnh tên sản phẩm.

### 3.3 BestOffer (AutoAccept / AutoDecline)
- `BestOfferService.ProcessAutoDecisionAsync()`:
  - Tự động accept nếu `offer ≥ autoAcceptPercent% * price`
  - Tự động decline nếu `offer < minOfferPercent% * price`
- Seller có thể accept/decline thủ công tại `Views/BestOffer/Index.cshtml`

### 3.4 Auction (Đấu Giá)
- `AuctionService` với Proxy Bidding: hệ thống tự đặt giá tăng đến mức tối đa của buyer
- Shill Bidding Prevention: seller không được đặt giá cho SP của mình
- Bid Increment tối thiểu để tránh tăng thêm 1₫
- Duration dropdown: 1/3/5/7/10 ngày

### 3.5 Rate Limiting (chống spam tạo SP)
```csharp
// Program.cs — policy "create-product"
options.AddPolicy("create-product", httpContext => {
    return RateLimitPartition.GetFixedWindowLimiter(sellerKey, _ => new {
        PermitLimit = 5,     // 5 lần tạo SP trong 1 phút
        Window = TimeSpan.FromMinutes(1)
    });
});
// ProductController.cs
[EnableRateLimiting("create-product")]
public async Task<IActionResult> Create(...)
```

---

## 4. Vấn Đề Kỹ Thuật Đáng Chú Ý

### Thread Safety khi ghi log
Dùng `SemaphoreSlim(1, 1)` trong `Program.cs` để đảm bảo ghi log file an toàn khi nhiều request đồng thời.

### IDbContextFactory thay vì DbContext trực tiếp
`ProductService` nhận `CloneEbayDbContext` qua DI (Scoped). Tránh race condition trong async operations.

### Auto-actions khi load danh sách
Mỗi lần seller vào trang Product Index, service tự động:
1. `AutoPublishScheduledAsync` — đăng bán những SP đã đến giờ
2. `AutoHideOutOfStockAsync` — ẩn SP hết hàng
3. `AutoRenewGoodTilCanceledAsync` — gia hạn tin sắp hết hạn

---

## 5. Bug Đã Fix

| Bug | Mô tả | Fix |
|-----|-------|-----|
| Title StringLength | Model `[StringLength(255)]` không khớp ViewModel `[StringLength(80)]` | Đổi Model thành 80, ALTER TABLE DB |

---

## 6. Hướng Phát Triển Tiếp Theo

- [ ] Thêm multi-currency (USD/VND)
- [ ] Tích hợp AI suggest giá dựa trên lịch sử bán
- [ ] Bulk listing (đăng nhiều SP cùng lúc từ CSV)
- [ ] SignalR real-time bid updates cho Auction

---

*⚠️ File này không commit lên Git — chỉ dùng nội bộ nhóm.*
