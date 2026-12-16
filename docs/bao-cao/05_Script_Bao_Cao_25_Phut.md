# Script Báo Cáo Demo — SellerHub (25–28 phút)

> **Môn:** PRN222 — Network Programming  
> **Thời lượng:** 25–28 phút + Q&A  
> **Người báo cáo:** cả nhóm (mỗi TV giới thiệu phần mình làm)  
> **Ngày cập nhật:** 2026-12-16

---

## ⏱ TỔNG QUAN TIMELINE

| Thời gian | Nội dung | Người trình bày |
|-----------|----------|----------------|
| 00:00 – 05:00 | Giới thiệu dự án + Kiến trúc MVC | TV trưởng (TV2) |
| 05:00 – 09:00 | Auth & Store — Đăng nhập, Đăng ký | TV1 |
| 09:00 – 15:00 | Product Management — 6 eBay NV | TV2 |
| 15:00 – 20:00 | Order & Shipping — Vòng đời đơn hàng | TV4 |
| 20:00 – 23:00 | Inventory, Voucher, Dispute | TV3 |
| 23:00 – 25:00 | Dashboard, Review + Kỹ thuật mạng nổi bật | TV5 + TV2 |
| 25:00 – 28:00 | Tổng kết + Q&A | Cả nhóm |

---

---

## PHẦN 1 — GIỚI THIỆU DỰ ÁN & KIẾN TRÚC (00:00 – 05:00)

### 🗣 Lời mở đầu (1 phút)

> *"Nhóm em xây dựng **SellerHub** — một nền tảng bán hàng mô phỏng eBay Seller Hub, cho phép người bán đăng sản phẩm, quản lý đơn hàng và xử lý thanh toán. Dự án dùng ASP.NET Core 9 MVC, EF Core, SQL Server."*

**Tech Stack — chiếu slide:**
```
Frontend  : Razor Views (.cshtml) + Bootstrap 5.3
Backend   : ASP.NET Core 9 MVC
ORM       : Entity Framework Core 9
Database  : SQL Server (CloneEbayDB)
Deploy    : Kubernetes (3 replicas)
```

---

### 🏗 Kiến trúc MVC (3 phút)

**Vẽ sơ đồ hoặc chiếu:**

```
┌─────────────────────────────────────────────────────┐
│                   BROWSER (Client)                   │
│         Gửi HTTP Request, nhận HTML/JSON             │
└──────────────────────┬──────────────────────────────┘
                       │  HTTP Request
                       ▼
┌─────────────────────────────────────────────────────┐
│              MIDDLEWARE PIPELINE                     │
│  StaticFiles → Session → RateLimiter → Auth → Route │
└──────────────────────┬──────────────────────────────┘
                       │
          ┌────────────┼─────────────┐
          ▼            ▼             ▼
     Controller    Controller   Controller
     (Account)    (Product)    (Order)...
          │            │             │
          ▼            ▼             ▼
       Service      Service      Service
     (AuthSvc)   (ProductSvc) (OrderSvc)
          │            │             │
          └────────────┼─────────────┘
                       ▼
              EF Core DbContext
                       │
                       ▼
                  SQL Server
                 (CloneEbayDB)
```

**Giải thích 3 lớp MVC:**

| Lớp | Thư mục | Vai trò |
|-----|---------|---------|
| **Model** | `Models/`, `ViewModels/` | Dữ liệu: entity DB + form data |
| **View** | `Views/` | Razor template, render HTML |
| **Controller** | `Controllers/` | Nhận request, gọi Service, trả View |

**+ Service Layer (không có trong MVC gốc):**
> *"Nhóm em thêm tầng Service giữa Controller và EF Core để tách biệt business logic, tránh béo Controller."*

**14 Controllers, 15 Services, 11 ViewModels — chiếu cây thư mục.**

---

### 🔄 Luồng Request tổng quát (1 phút)

> *"Mỗi khi user ấn một button, luồng đi như sau:"*

```
User click button
      ↓
HTML Form POST /Product/Create
      ↓
Middleware: kiểm tra Cookie Auth → có role VerifiedSeller không?
      ↓
ProductController.Create(POST) nhận dữ liệu
      ↓
ModelState.IsValid? → nếu không → trả lại View với lỗi
      ↓
ProductService.CreateAsync() → validate business rules
      ↓
EF Core: db.Products.Add(product) → db.SaveChangesAsync()
      ↓
TempData["Success"] → RedirectToAction(Index)
      ↓
Browser hiển thị danh sách SP + thông báo thành công
```

---

---

## PHẦN 2 — AUTH & STORE (05:00 – 09:00) | TV1

### 🔐 Demo: Đăng nhập (2 phút)

**Mở trình duyệt → `http://localhost:5000`**

> *"Trang mặc định trỏ về Login. Đây là do route config trong Program.cs:"*

```csharp
// Program.cs
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");
```

**Nhập username + password → ấn Đăng nhập:**

```
Luồng khi ấn nút "Đăng nhập":

[POST] /Account/Login
         ↓
AccountController.Login(LoginViewModel model)
         ↓
ModelState.IsValid? (validate Required fields)
         ↓
AuthService.AuthenticateAsync("nguyenseller", "Password@123")
  ├── Query DB: WHERE Email=? OR Username=? OR Phone=?
  ├── PasswordHasher.VerifyHashedPassword() → PBKDF2 verify
  └── Trả về (User object, StoreName)
         ↓
SignInUserCookieAsync(user, storeName)
  ├── Tạo Claims: NameIdentifier=userId, Name=username, Role=VerifiedSeller
  ├── HttpContext.SignInAsync(CookieAuthenticationDefaults)
  └── Browser lưu Cookie ".AspNetCore.Cookies"
         ↓
RedirectToAction → Dashboard
```

**Điểm nhấn kỹ thuật mạng:**
> *"Mật khẩu được băm bằng **PBKDF2** — chuẩn bảo mật của ASP.NET Core Identity. Mỗi lần hash có salt ngẫu nhiên, nên cùng mật khẩu → hash khác nhau. Chống được rainbow table attack."*

---

### 🏪 Demo: Chuyển sang Seller (1 phút)

**Ấn nút "Bắt đầu bán hàng":**

```
AccountController.SwitchToSeller()
  ├── User đã có Store + role VerifiedSeller → Redirect Dashboard
  └── Chưa có Store → RegisterSeller form (điền sẵn thông tin)
```

---

### 📋 Demo: Đăng ký Seller (1 phút)

**Mở form RegisterSeller — chiếu form multi-step:**

> *"Form đăng ký có nhiều trường validate phía server: email trùng, username trùng, số điện thoại hợp lệ. Sau khi đăng ký thành công được gán role Seller, cần admin duyệt lên VerifiedSeller."*

---

---

## PHẦN 3 — PRODUCT MANAGEMENT (09:00 – 15:00) | TV2

### 📦 Demo: Tạo sản phẩm (3 phút)

**Vào Product → Đăng sản phẩm mới → Điền form → Ấn "Đăng bán"**

> *"Luồng đầy đủ khi ấn nút Đăng bán:"*

```
[POST] /Product/Create  (Form với ~15 fields)
         ↓
[Middleware] RateLimiter "create-product": 5 lần/phút/seller
  → Quá giới hạn? → HTTP 429 "Bạn thao tác quá nhanh"
         ↓
[Middleware] Auth: role VerifiedSeller?
  → Không đủ role? → HTTP 403
         ↓
ProductController.Create(ProductCreateViewModel vm)
         ↓
ModelState.IsValid?
  Các validation attributes:
  - [Required] Title, Condition, ShippingType, ReturnPolicy
  - [StringLength(80)] Title
  - [Range(0.01, 99999999)] Price
  → Nếu lỗi → trả View với ValidationSummary đỏ
         ↓
ProductService.CreateAsync(sellerId, vm)
  │
  ├─ [1] NV1 Anti-Off-eBay: CheckContentPolicy(title, desc)
  │       Regex check 6 pattern:
  │       - SĐT VN: \b0[3-9]\d{8}\b
  │       - Email: [a-zA-Z0-9]+@[...]+\.[a-zA-Z]{2,}
  │       - URL: https?://|www\.
  │       - Mạng XH: facebook|zalo|instagram...
  │       → Phát hiện? → return error "Title chứa số điện thoại"
  │
  ├─ [2] ValidateListingRules():
  │       - Auction: ReservePrice > StartPrice?
  │       - BestOffer: AutoAccept > AutoDecline?
  │       - FlatRate: ShippingCost > 0?
  │
  ├─ [3] SaveImagesAsync(): validate MIME, 5MB/file, lưu wwwroot/uploads/
  │
  ├─ [4] Tạo Product entity với 20+ fields
  │       listingExpiresAt = UtcNow + 30 ngày   (NV5)
  │
  ├─ [5] db.Products.Add(product)
  │       db.Inventories.Add(new Inventory { Quantity = vm.Quantity })
  │
  └─ [6] await db.SaveChangesAsync()
         ↓
TempData["Success"] = "Đã đăng sản phẩm thành công!"
RedirectToAction(Index) → 302 Redirect
```

---

### 🛡️ Demo: NV1 — Anti-Off-eBay (1 phút)

**Thử tạo SP với Title = "Áo đẹp 0912345678" → ấn Đăng:**

> *"Hệ thống từ chối ngay với lỗi: 'Tiêu đề chứa số điện thoại — vi phạm chính sách Anti-Off-eBay.' Regex chặn SĐT Việt Nam, email, link URL, tên mạng xã hội, @username."*

---

### 🏷️ Demo: NV2 — Promoted Listings (30 giây)

**Tạo SP với Ad rate 10% → xem badge "Promoted 10%" trong danh sách.**

---

### ⏱️ Demo: NV5 — Tin đã kết thúc & Relist (1 phút)

**Vào tab "Đã kết thúc" → ấn nút "Đăng lại":**

```
[POST] /Product/Relist/42
         ↓
ProductService.RelistAsync(productId=42, sellerId)
  ├── Load SP cũ từ DB
  ├── Tạo Product mới (copy toàn bộ fields)
  ├── listingExpiresAt = UtcNow + 30 ngày (Good Til Canceled mới)
  ├── Tạo Inventory mới
  └── SaveChangesAsync()
         ↓
TempData["Success"] = "Đã đăng lại sản phẩm #43"
```

---

### 🏆 Demo: NV6 — QuantitySold (30 giây)

**Chỉ vào số "15 đã bán" cạnh tên SP:**

> *"Số này không lưu trong DB, tính động từ OrderItems mỗi lần load trang:"*
```csharp
var soldMap = await _db.OrderItems
    .Where(oi => productIds.Contains(oi.ProductId ?? 0))
    .GroupBy(oi => oi.ProductId!.Value)
    .Select(g => new { g.Key, Sold = g.Sum(oi => oi.Quantity ?? 0) })
    .ToDictionaryAsync(g => g.Key, g => g.Sold);
```

---

---

## PHẦN 4 — ORDER & SHIPPING (15:00 – 20:00) | TV4

### 🛒 Demo: Vòng đời đơn hàng (3 phút)

**Vào Order → chọn đơn hàng đang ở trạng thái Pending:**

```
Vòng đời đơn hàng:

AwaitingPayment  (nếu seller bật RequireImmediatePayment=false)
      ↓
  Pending         (đơn mới, chờ seller xác nhận)
      ↓
 Confirmed        (seller xác nhận, chuẩn bị hàng)
      ↓
  Shipping        (đã giao vận chuyển, có mã vận đơn)
      ↓
 Delivered        (buyer xác nhận nhận hàng)
      ↓
 [Escrow Released: giải ngân tiền cho seller sau 3 ngày]
```

**Ấn nút "Xác nhận đơn hàng" (Pending → Confirmed):**

```
[POST] /Order/Confirm/15
         ↓
OrderController.Confirm(orderId=15)
  └── sellerId = lấy từ Claims
         ↓
OrderFulfillment.ConfirmAsync(db, order, sellerId)
  ├── Kiểm tra transition hợp lệ: Pending → Confirmed ✓
  ├── Cập nhật ShippingInfo.Status = "Confirmed"
  ├── Ghi OrderStatusChange { From="Pending", To="Confirmed", At=UtcNow }
  └── EscrowService.ApplyFulfillment() → cập nhật trạng thái giữ tiền
         ↓
db.SaveChangesAsync()
         ↓
Redirect lại trang chi tiết đơn hàng
```

---

### 🚚 Demo: Nhập mã vận đơn (1 phút)

**Ấn nút "Nhập mã vận đơn" → nhập "GHN123456" → Lưu:**

```
[POST] /Order/Ship/15
  body: { trackingNumber: "GHN123456" }
         ↓
OrderService.ShipAsync(orderId, sellerId, trackingNumber)
  ├── Validate tracking number không rỗng
  ├── ShippingInfo.TrackingNumber = "GHN123456"
  ├── Status = "Shipping"
  └── SaveChangesAsync()
         ↓
Hiển thị Shipping Label có thể in
```

---

### ❌ Demo: Yêu cầu hủy đơn + BackgroundService (1 phút)

**Buyer yêu cầu hủy → Seller thấy badge "⚠ Chờ duyệt hủy":**

> *"Nếu seller không xử lý trong 3 ngày, có một **Background Service** chạy tự động:"*

```csharp
// CancellationExpiryService — chạy mỗi 5 phút
using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
do {
    var expired = db.ShippingInfos
        .Where(s => s.CancellationStatus == "Requested"
                 && s.CancellationRequestedAt <= DateTimeOffset.UtcNow.AddDays(-3))
    // → Tự động resolve, giải phóng đơn
} while (await timer.WaitForNextTickAsync(stoppingToken));
```

> *"Đây là `IHostedService` — dịch vụ nền của ASP.NET Core, chạy song song với web server, không cần cronjob ngoài."*

---

### 💰 Demo: Escrow (30 giây)

**Vào tab Escrow → thấy Payment "Held":**

> *"Tiền buyer thanh toán được giữ 3 ngày sau khi giao hàng thành công. Nếu có khiếu nại → Frozen. Sau 3 ngày không có issue → Released (giải ngân)."*

---

---

## PHẦN 5 — INVENTORY & VOUCHER (20:00 – 23:00) | TV3

### 📊 Demo: Tồn kho (1 phút)

**Vào Inventory:**

> *"Màn hình tồn kho cho thấy tất cả sản phẩm, có badge cảnh báo sắp hết hàng (< 5 cái). Filter: Tất cả / Sắp hết / Hết hàng."*

**Ấn "Cập nhật số lượng" → nhập 50 → Lưu:**

```
[POST] /Inventory/Edit/7
  body: { quantity: 50 }
         ↓
InventoryService.UpdateAsync(inventoryId, quantity=50)
  ├── Load Inventory record
  ├── inventory.Quantity = 50
  └── SaveChangesAsync()
         ↓
Nếu SP trước đó bị ẩn do hết hàng → ProductService.AutoHideOutOfStockAsync
  → Tự động bỏ prefix [ẨN] khi stock > 0
```

---

### 🎟️ Demo: Coupon (1 phút)

**Tạo mã giảm giá "SALE20" → 20% → hết hạn 31/12/2026:**

```
[POST] /Coupon/Create
  body: { code: "SALE20", discountPercent: 20, expiresAt: "2026-12-31" }
         ↓
CouponService.CreateAsync()
  ├── Check trùng mã trong cùng store
  ├── Tạo Coupon entity
  └── SaveChangesAsync()
```

**Buyer nhập mã → ấn Áp dụng:**

```
[POST] /Coupon/Validate
  body: { code: "SALE20", storeId: 3 }
         ↓
CouponService.ValidateAsync()
  ├── Coupon tồn tại?
  ├── Còn hạn? (ExpiresAt > UtcNow)
  ├── Còn lượt dùng? (UsedCount < MaxUses)
  └── Trả về discountPercent → frontend tính giá
```

---

### ⚖️ Demo: Dispute (1 phút)

**Mở khiếu nại cho đơn hàng #15:**

> *"Khi buyer mở dispute, EscrowService tự động Freeze tiền — không giải ngân cho seller cho đến khi dispute được giải quyết."*

---

---

## PHẦN 6 — DASHBOARD & KỸ THUẬT MẠNG (23:00 – 25:00)

### 📈 Dashboard (TV5 — 1 phút)

**Vào Dashboard:**

> *"Dashboard hiển thị: doanh thu tháng, số đơn theo trạng thái, top sản phẩm. Data được cache 60 giây để không query DB liên tục:"*

```csharp
// DashboardService — IMemoryCache
var cacheKey = $"dashboard_stats_{sellerId}";
if (!_cache.TryGetValue(cacheKey, out DashboardStatsVm? stats))
{
    // Chỉ query DB lần đầu hoặc sau 60 giây
    stats = await BuildStatsAsync(sellerId);
    _cache.Set(cacheKey, stats, TimeSpan.FromSeconds(60));
}
```

---

### 🌐 Kỹ thuật mạng nổi bật — PRN222 (TV2 — 2 phút)

**Slide tổng kết:**

#### 1. Rate Limiting — FixedWindow
```
60 request/phút/IP  → chống DDoS
5 lần tạo SP/phút/seller → chống spam listing
→ HTTP 429 Too Many Requests khi vượt
```

#### 2. Cookie Authentication
```
Đăng nhập → Claims → Cookie HttpOnly 8h
Phân quyền role: Buyer / Seller / VerifiedSeller / Admin
→ [Authorize(Roles="VerifiedSeller")] trên action
```

#### 3. Data Protection — Multi-instance
```
3 Kubernetes pods → phải dùng chung key mã hóa cookie
→ PersistKeysToFileSystem → Shared Volume
→ User đăng nhập pod 1, request đến pod 2 vẫn valid
```

#### 4. Health Check
```
GET /health → 200 OK "Healthy"
Kubernetes dùng để: liveness probe, readiness probe
→ Pod không healthy → K8s tự restart
```

#### 5. SemaphoreSlim — Thread Safety
```
Nhiều request lỗi đồng thời → nhiều thread ghi log cùng lúc
→ SemaphoreSlim(1,1) → chỉ 1 thread ghi tại 1 thời điểm
→ Tránh corrupt log file
```

---

---

## PHẦN 7 — TỔNG KẾT (25:00 – 28:00)

### ✅ Những gì đã làm được

```
✅ MVC architecture + Service Layer
✅ 14 Controllers, 15 Services, 15+ DB tables
✅ Cookie Auth + Session + Role-based Authorization
✅ Rate Limiting (DDoS protection)
✅ 6 eBay Business NV (Anti-Off-eBay, Promoted, Shipping, Payment, Duration, QuantitySold)
✅ Order lifecycle đầy đủ 7 trạng thái
✅ Escrow payment flow
✅ Background Service (IHostedService)
✅ Webhook (ShippingEvents)
✅ Health Check
✅ Kubernetes 3 replicas + Rolling Update (Zero Downtime)
✅ xUnit Tests
✅ Password PBKDF2
✅ IMemoryCache
```

### ❌ Hạn chế / Chưa làm được

```
❌ SignalR real-time (Auction bid update, Order notification)
❌ Payment Gateway thực (chỉ mock Escrow)
❌ Email notification
❌ Full-text search (chỉ LIKE query)
```

### 🚀 Hướng mở rộng

```
→ Thêm SignalR cho real-time bid/chat
→ Tích hợp VNPay/MoMo payment gateway
→ Elasticsearch cho search sản phẩm
→ Redis thay MemoryCache (scale out)
```

---

---

## 📌 TIPS KHI BÁO CÁO

### Câu hỏi hay gặp & trả lời nhanh

**Q: Tại sao dùng Cookie Auth thay JWT?**
> *"Dự án là MVC server-render, không có SPA riêng. Cookie Auth tích hợp sẵn với Razor, đơn giản hơn JWT trong context này."*

**Q: SignalR ở đâu?**
> *"Hiện chưa implement. Điểm cần thêm là real-time bid update trong Auction và notification khi có đơn mới."*

**Q: Singleton pattern ở đâu?**
> *"IMemoryCache và DataProtection được đăng ký Singleton bởi framework. CancellationExpiryService là Singleton (IHostedService). Logger là Singleton. SemaphoreSlim trong Program.cs cũng là Singleton (captured closure)."*

**Q: Khác gì với SignalR?**
> *"SignalR dùng WebSocket/Long Polling để server push message real-time xuống client. Project này dùng HTTP polling truyền thống — user F5 để thấy update mới."*

**Q: Thread-safe ở đâu?**
> *"SemaphoreSlim trong log writer. IDbContextFactory trong BackgroundService để tạo DbContext mới mỗi scope, tránh race condition."*

**Q: Tại sao cần IDbContextFactory trong BackgroundService?**
> *"DbContext là Scoped — sống theo HTTP request. BackgroundService là Singleton — sống suốt vòng đời app. Không thể inject Scoped vào Singleton trực tiếp → phải dùng IServiceScopeFactory tạo scope mới mỗi lần dùng."*

---

### Thứ tự demo tốt nhất

1. **Mở sẵn:** trình duyệt tại `localhost:5000`, SQL Server đang chạy
2. **Tài khoản demo:** `nguyenseller` / `Password@123` (role VerifiedSeller)
3. **Có sẵn dữ liệu mẫu:** ít nhất 5 SP, 3 đơn hàng ở các trạng thái khác nhau
4. **Chuẩn bị slide:** sơ đồ MVC + luồng request tổng quát
5. **Mở sẵn VS Code/Rider:** các file ProductService.cs, Program.cs để chỉ code nhanh

---

*⚠️ File này không commit lên Git — chỉ dùng nội bộ nhóm.*
