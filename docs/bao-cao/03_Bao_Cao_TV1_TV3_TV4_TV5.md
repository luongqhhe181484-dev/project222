# Báo Cáo Thành Viên 1, 3, 4, 5

> **Dự án:** SellerHub (PRN222)  
> **Ngày cập nhật:** 2026-12-16

---

## TV1 — Auth & Store (luongqhhe181484-dev | HE181484 | 21 commits)

### Phụ trách
Module xác thực người dùng và quản lý gian hàng. Nền tảng cho toàn bộ hệ thống.

### Tính năng đã làm

#### 1. Xác thực người dùng (AuthService)
- Đăng nhập đa phương thức: Email / Username / Số điện thoại
- Mật khẩu băm **PBKDF2** dùng `PasswordHasher<User>` của ASP.NET Core Identity
- Password migration: tự nâng cấp hash cũ lên PBKDF2 mới khi đăng nhập thành công
- Cookie Authentication: expire 8 giờ, HttpOnly, path `/Account/Login`
- Role-based: Buyer / Seller / VerifiedSeller / Admin

#### 2. Đăng ký Seller (RegisterSeller)
- Form đa bước: thông tin cá nhân → thông tin gian hàng → xác nhận
- Validate trùng email/username khi đăng ký
- Gắn role `Seller` ngay sau đăng ký, `VerifiedSeller` sau khi admin duyệt

#### 3. Gian hàng (StoreService)
- CRUD thông tin gian hàng: tên, mô tả, logo, banner
- Public Store page: `/store/{id}` — hiển thị SP đang bán của seller
- Store Profile: seller tự cập nhật thông tin

#### 4. DbSeeder
- Tự động seed tài khoản mẫu khi khởi động (`EnsureCreatedAsync`)
- Gọi `EnsureSchemaUpdatesAsync` để áp các ALTER TABLE tự động
- Mật khẩu seed đã được hash PBKDF2 (không lưu plain text)

#### 5. UI/UX Redesign
- **Home page** (Mavio theme): hero section, featured products, categories
- **Login page**: modern card layout, gradient background
- **RegisterSeller**: multi-step form với progress indicator
- **Header** (`_Header.cshtml`): navigation, cart icon, seller menu

#### 6. Kubernetes Deployment (`k8s/deployment.yaml`)
- 3 replicas → High Availability
- **RollingUpdate**: `maxUnavailable: 0`, `maxSurge: 1` → Zero Downtime Deploy
- `terminationGracePeriodSeconds: 30` → graceful shutdown
- `minReadySeconds: 10` → pod stable trước khi rolling tiếp

#### Kỹ thuật PRN222 nổi bật
- Cookie Authentication (HTTP stateful auth)
- Password hashing PBKDF2 (network security)
- Session management
- Load Balancing (K8s)

---

## TV3 — Inventory & Voucher (Trungkomono | HE187063 | 29 commits)

### Phụ trách
Module quản lý tồn kho, mã giảm giá, và khiếu nại — hậu kỳ của quy trình bán hàng.

### Tính năng đã làm

#### 1. Quản lý tồn kho (InventoryService)
- Danh sách tồn kho theo seller, phân trang 15 items/trang
- Filter: tất cả / sắp hết (< 5 SP) / hết hàng (= 0)
- Tìm kiếm theo tên sản phẩm
- Cập nhật số lượng tồn kho trực tiếp
- Badge cảnh báo: `"X sản phẩm sắp hết hàng"`, `"Y sản phẩm hết hàng"`
- Liên kết trực tiếp đến Product Edit để bổ sung hàng

#### 2. Coupon / Mã giảm giá (CouponService)
- Tạo coupon: mã, % giảm giá, ngày hết hạn, số lần dùng tối đa
- Validate mã: kiểm tra còn hạn, còn lượt dùng, thuộc đúng cửa hàng
- Trừ giá tự động khi buyer áp dụng mã
- Quản lý: xem danh sách, kích hoạt/vô hiệu hóa
- View `Validate.cshtml`: form nhập mã coupon

#### 3. Dispute / Khiếu nại (DisputeService)
- Mở khiếu nại: buyer hoặc seller tạo dispute cho đơn hàng
- Trạng thái: Open → InReview → Resolved / Rejected
- Ghi lịch sử thay đổi trạng thái
- Liên kết với đơn hàng và Payment (EscrowService tự động Freeze khi có dispute)

#### Kỹ thuật PRN222 nổi bật
- EF Core Include/Where phức tạp (Inventory → Product → Seller)
- Pagination pattern
- Business rule validation (coupon expiry, stock count)

---

## TV4 — Order & Shipping (minhchn103 | 41 commits)

### Phụ trách
Module xử lý đơn hàng và vận chuyển — phức tạp nhất trong dự án.

### Tính năng đã làm

#### 1. Vòng đời đơn hàng (OrderService)
```
AwaitingPayment → Pending → Confirmed → Shipping → Delivered
                                ↓
                         CancellationRequested
                                ↓
                           Cancelled / Rejected

           Delivered → ReturnRequested → ReturnApproved → Returned
```

- Tách đơn theo cửa hàng (mixed-cart): 1 đơn mua nhiều shop → mỗi shop thấy phần của mình
- `SellerOrders()` query: LINQ phức tạp lọc item theo seller, lấy parcel tương ứng

#### 2. OrderFulfillment (`OrderFulfillment.cs` ~330 dòng)
- Logic xử lý giao hàng riêng biệt cho từng shop trong đơn
- State machine: validate transition hợp lệ trước khi thực hiện
- Tích hợp `RequireImmediatePayment` từ TV2: đơn không thanh toán ngay → `AwaitingPayment`
- Ghi `OrderStatusChange` cho mỗi lần đổi trạng thái

#### 3. Shipping & Tracking
- Tạo Shipping Label: in PDF-style với mã vận đơn, địa chỉ giao
- `ShippingEventsController`: webhook nhận update từ đơn vị vận chuyển
- Tracking number lưu vào `ShippingInfo.TrackingNumber`
- Hiển thị timeline trạng thái kiện hàng

#### 4. Hủy đơn
- Buyer yêu cầu hủy → Seller xử lý (approve/reject) trong 3 ngày
- **`CancellationExpiryService`** (BackgroundService):
  ```csharp
  // Chạy mỗi 5 phút, tự động xử lý yêu cầu hủy quá hạn
  using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
  ```
- Thread-safe: dùng `IServiceScopeFactory` để tạo scope mới mỗi tick

#### 5. Trả hàng (Return)
- Buyer yêu cầu → Seller approve → Buyer gửi hàng về → Seller nhận
- In Return Label riêng
- Kết nối với EscrowService: freeze tiền khi có return request

#### 6. Escrow — Giữ tiền (EscrowService)
```
Buyer thanh toán → Held (giữ 3 ngày sau Delivered) → Released (giải ngân)
                        ↓
              Có dispute/return → Frozen → Review → Released/RefundPending
```
- `HoldDays = 3` ngày
- Tự động freeze khi có `ReturnRequest` active
- `RefundPending`: đánh dấu chờ hoàn tiền (chưa tích hợp payment gateway)

#### 7. xUnit Tests (`Tests/OrderFulfillmentTests.cs`)
- 143 dòng tests cho `OrderFulfillment` logic
- Test các trường hợp: tracking number hợp lệ/không hợp lệ, tách shop, hủy, trả hàng

#### Kỹ thuật PRN222 nổi bật
- **BackgroundService / IHostedService**: `CancellationExpiryService`
- **PeriodicTimer**: thay thế `Timer` cũ, hỗ trợ `CancellationToken`
- **Webhook**: `ShippingEventsController` nhận HTTP POST từ bên ngoài
- Complex LINQ queries (multi-table, GroupBy, mixed-cart)
- State machine pattern
- **IDbContextFactory**: tạo `DbContext` trong background service (không dùng scoped DI)

---

## TV5 — Review & Dashboard (anhvdhe180847 | HE180847 | 1 commit)

### Phụ trách
Module đánh giá sản phẩm và bảng điều khiển thống kê.

### Tính năng đã làm

#### 1. Review / Đánh giá (ReviewService)
- Buyer đánh giá sản phẩm sau khi mua (1–5 sao + comment)
- Seller phản hồi đánh giá
- Tính điểm trung bình rating theo sản phẩm

#### 2. Dashboard (DashboardService + IMemoryCache)
```csharp
// Cache stats 60 giây để không query DB liên tục
var cacheKey = $"dashboard_stats_{sellerId}";
if (!_cache.TryGetValue(cacheKey, out DashboardStatsVm? stats))
{
    // Query DB...
    _cache.Set(cacheKey, stats, TimeSpan.FromSeconds(slidingExpiration));
}
```
- Doanh thu tháng hiện tại (từ Delivered orders)
- Số đơn theo từng trạng thái (AwaitingPayment, Pending, Shipping, Delivered...)
- Số sản phẩm đang bán / đã kết thúc
- `InvalidateSellerCache(sellerId)`: xóa cache khi có đơn mới

#### 3. Report
- Thống kê theo khoảng thời gian
- Top sản phẩm bán chạy
- Biểu đồ doanh thu (Chart.js)

#### Kỹ thuật PRN222 nổi bật
- **IMemoryCache**: in-process cache, tránh N+1 queries
- Interface-based DI: `IDashboardService` → `DashboardService`
- Async aggregate queries với EF Core

---

*⚠️ File này không commit lên Git — chỉ dùng nội bộ nhóm.*
