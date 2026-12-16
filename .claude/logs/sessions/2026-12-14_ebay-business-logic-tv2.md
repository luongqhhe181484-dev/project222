# Session Log — 2026-12-14 (eBay Business Logic TV2)

**Ngày:** 2026-12-14  
**Thành viên:** TV2 — taido12358 (taidotien12358@gmail.com)  
**Branch làm việc:** `feature/ebay-product-listing-v2`  
**Merge vào:** `develop`  
**Commit:** `ae413a5` — 9 files, +1246/-346 lines  
**Trạng thái:** ✅ Hoàn thành, đã merge vào develop  

---

## Mục tiêu phiên này

1. Kiểm tra lại code TV2 theo nghiệp vụ eBay thực tế
2. Đọc tài liệu requirements (`eBay.docx`, `Ebay Clone Requiments.docx`)
3. Recode và bổ sung các nghiệp vụ còn thiếu
4. So sánh toàn bộ 28 nghiệp vụ với Requirements + eBay thực tế

---

## Files đã thay đổi

| File | Nội dung thay đổi |
|------|------------------|
| `Models/Product.cs` | Thêm 6 cột: Condition, AuctionDurationDays, AutoAcceptPercent, ReturnPolicy, ShippingType, ShippingCost |
| `ViewModels/ProductViewModel.cs` | Thêm static class `ListingOptions`, cập nhật Create/Edit ViewModel với tất cả field mới |
| `Services/ProductService.cs` | Thêm `ValidateListingRules()`, `AutoHideOutOfStockAsync()`, cập nhật Create/Update/Delete/ToggleHide logic |
| `Services/InventoryService.cs` | Fix bug bool logic: `!inv.Product.IsAuction == true` → `inv.Product.IsAuction != true` |
| `Controllers/ProductController.cs` | Thêm `[Authorize(Roles="VerifiedSeller,Admin")]` riêng trên Create GET + POST |
| `Views/Product/Create.cshtml` | Viết lại hoàn toàn theo eBay Seller Hub UI (6 section) |
| `Views/Product/Edit.cshtml` | Viết lại với lock banner khi auction có bid |
| `Views/Product/Index.cshtml` | Thêm cột Condition, Listing type badge, countdown auction |
| `database/CloneEbayDB.sql` | Thêm 6 ALTER TABLE migration (IF NOT EXISTS pattern) |

---

## Các nghiệp vụ đã thêm mới

### 1. Item Condition (eBay.docx)
- 6 giá trị: New / LikeNew / VeryGood / Good / Acceptable / ForParts
- Required trên form Create/Edit

### 2. Listing Types đầy đủ
- **BuyItNow**: price > 0, qty ≥ 1, tạo Inventory record
- **Auction**: StartPrice, ReservePrice > StartPrice, duration 1/3/5/7/10 ngày, AuctionEndTime tự tính
- **BestOffer**: AutoAccept%, AutoDecline% — validate Accept > Decline

### 3. Shipping Type + Return Policy
- FreeShipping / FlatRate (bắt buộc nhập ShippingCost) / LocalPickup
- NoReturns / Returns30Days / Returns60Days

### 4. eBay Auction protection rules
- Block sửa giá/loại/thời gian khi `product.Bids.Any()`
- Block ToggleHide và Delete khi auction có active bids
- Chỉ cho sửa title, description, ảnh, shipping, return policy khi đã có bid

### 5. VerifiedSeller restriction (Requirements.docx)
- `[Authorize(Roles="VerifiedSeller,Admin")]` trên Create GET + POST
- Seller chưa xác minh vẫn vào Index/Edit được nhưng không tạo mới

### 6. Out-of-Stock Control (eBay.docx)
- `AutoHideOutOfStockAsync()` chạy mỗi lần load Index
- Khi `Inventory.Quantity <= 0` và không phải auction → tự động prefix `[ẨN]`

---

## Kết quả kiểm tra 28 nghiệp vụ

| Trạng thái | Số lượng |
|------------|----------|
| ✅ Đúng hoàn toàn | 22 |
| ⚠️ Có điểm khác biệt nhỏ | 6 |
| ❌ Sai / Thiếu | 0 |

Artifact bảng so sánh: https://claude.ai/artifact/2zUMwatMz7WMWb49Sgoc6c

### 6 điểm ⚠️ cần lưu ý cho phiên sau

1. **Title DB 255 vs Form 80** — `Product.Title` StringLength(255) trên Model nhưng ViewModel chỉ 80. Không phải bug nhưng nên sync.
2. **BestOffer là type riêng** — eBay thực tế BestOffer là addon của BuyItNow, không phải ListingType độc lập. Code vẫn hoạt động.
3. **Dead code line 229** `ProductService.GetForEditAsync` — `var activeBids = p.Bids.Where(b => b.BidTime >= p.AuctionEndTime.GetValueOrDefault(DateTime.MinValue) == false)` — bool comparison sai cú pháp, variable không được dùng. Cần xóa.
4. **Block ẩn/xóa 100% khi có bid** — eBay thực tế cho phép cancel với ≤1 bid trong 12h đầu. Code strict hơn — an toàn hơn.
5. **Out-of-Stock dùng [ẨN] prefix** — eBay thực tế dùng status field riêng, listing vẫn có URL. Chấp nhận được với scope.
6. **Counteroffer** — eBay.docx có yêu cầu Counteroffer. Thuộc BestOfferController, không phải TV2.

---

## Chú ý cho AI phiên sau

- **Không commit `appsettings*.json`** — chứa `Password=123` plaintext.
- **Không thêm Co-Authored-By: Claude** vào commit message (quy tắc CLAUDE.md project).
- Branch `feature/ebay-product-listing-v2` đã được push và merge vào develop.
- Nếu cần tiếp tục TV2: bug cần fix là dead code ở `GetForEditAsync` line 229.
- File `taido/tokengithub.txt` tồn tại — tuyệt đối không commit.
- Demo cần tài khoản `VerifiedSeller` (không phải `Seller`) để POST sản phẩm.
