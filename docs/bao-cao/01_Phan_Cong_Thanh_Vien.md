# Phân Công & Thống Kê Công Việc Từng Thành Viên

> **Dự án:** SellerHub (PRN222)  
> **Ngày cập nhật:** 2026-12-16

---

## 1. Bảng Phân Công Tổng Thể

| TV | Tên | MSSV | GitHub | Module | Commits | % Đóng góp |
|----|-----|------|--------|--------|---------|-----------|
| TV1 | — | HE181484 | luongqhhe181484-dev | Auth, Store, UI | 21 | 15% |
| TV2 | Đỗ Tiến Tài | HE181416 | taido12358 | Product, eBay NV | 44 | 32% |
| TV3 | — | HE187063 | Trungkomono | Inventory, Voucher, Dispute | 29 | 21% |
| TV4 | — | — | minhchn103 | Order, Shipping, Escrow | 41 | 30% |
| TV5 | Vũ Đức Anh | HE180847 | anhvdhe180847 | Review, Dashboard | 1 | 2% |
| | | | | **Tổng** | **136** | **100%** |

---

## 2. Chi Tiết Files Phụ Trách

### TV1 — Auth & Store (21 commits)

**Controllers:**
- `AccountController.cs` — đăng nhập, đăng xuất, đăng ký seller

**Services:**
- `AuthService.cs` — xác thực, băm mật khẩu PBKDF2
- `StoreService.cs` — quản lý gian hàng
- `DbSeeder.cs` — seed tài khoản + dữ liệu mẫu

**Models:**
- `User.cs`, `Store.cs`, `Address.cs`
- `RegisterSellerViewModel.cs`, `LoginViewModel.cs`

**Views:**
- `Views/Account/Login.cshtml` — UI đăng nhập mới (Mavio theme)
- `Views/Account/RegisterSeller.cshtml` — form đăng ký đa bước
- `Views/Home/Index.cshtml` — trang chủ redesign
- `Views/Shared/_Header.cshtml` — navigation header

**Khác:**
- `k8s/deployment.yaml` — Kubernetes 3 replicas
- `wwwroot/css/home-mavio.css` — CSS theme trang chủ
- `wwwroot/css/login.css`, `register-seller.css`

---

### TV2 — Product Management (44 commits)

**Controllers:**
- `ProductController.cs` — CRUD + hide/show + relist

**Services:**
- `ProductService.cs` — toàn bộ nghiệp vụ sản phẩm (~630 dòng)
- `BestOfferService.cs` — xử lý trả giá (AutoAccept/AutoDecline)
- `AuctionService.cs` — đấu giá, proxy bidding, shill bidding prevention

**ViewModels:**
- `ProductViewModel.cs` — ProductListViewModel, ProductCreateViewModel, ProductEditViewModel, ListingOptions

**Models:**
- `Product.cs` — 20+ cột, full eBay fields
- `BestOffer.cs`, `Bid.cs`

**Views:**
- `Views/Product/Create.cshtml` — form tạo SP (~400 dòng)
- `Views/Product/Edit.cshtml` — form sửa SP (~400 dòng)
- `Views/Product/Index.cshtml` — danh sách + filter
- `Views/Auction/Index.cshtml`, `Detail.cshtml`
- `Views/BestOffer/Index.cshtml`

**Database:**
- `database/CloneEbayDB.sql` — thêm 6+ cột mới cho Product

**6 Nghiệp vụ eBay đã implement:**

| NV | Tính năng | Chi tiết |
|----|-----------|---------|
| NV1 | Anti-Off-eBay | Regex chặn 6 loại: SĐT VN, +84, email, URL, mạng XH, @username |
| NV2 | Promoted Listings | Cột `adRate` (0–20%), badge hiển thị, form input |
| NV3 | Shipping Cost | FreeShipping / FlatRate / LocalPickup + ShippingCost |
| NV4 | Immediate Payment | Cột `requireImmediatePayment`, toggle form, AwaitingPayment flow |
| NV5 | Listing Duration | `listingExpiresAt` GoodTilCanceled 30 ngày, auto-renew, tab Ended, Relist |
| NV6 | QuantitySold | Tính từ `OrderItems.Sum(quantity)`, hiển thị "X đã bán" |

---

### TV3 — Inventory & Voucher (29 commits)

**Controllers:**
- `InventoryController.cs` — xem, cập nhật tồn kho
- `CouponController.cs` — tạo, quản lý, validate coupon
- `DisputeController.cs` — khiếu nại đơn hàng

**Services:**
- `InventoryService.cs` — phân trang, lọc hàng sắp hết/hết
- `CouponService.cs` — tạo mã, validate, trừ giá
- `DisputeService.cs` — mở/đóng khiếu nại

**Models:**
- `Inventory.cs`, `Coupon.cs`, `Dispute.cs`

**ViewModels:**
- `InventoryViewModel.cs`, `CouponViewModel.cs`, `DisputeViewModel.cs`

**Views:**
- `Views/Inventory/Edit.cshtml`
- `Views/Coupon/Index.cshtml`, `Validate.cshtml`

---

### TV4 — Order & Shipping (41 commits)

**Controllers:**
- `OrderController.cs` — danh sách đơn, chi tiết, xử lý đơn
- `ShippingEventsController.cs` — webhook nhận sự kiện vận chuyển

**Services:**
- `OrderService.cs` — vòng đời đơn hàng (~440 dòng)
- `OrderFulfillment.cs` — xử lý giao hàng theo cửa hàng (~330 dòng)
- `EscrowService.cs` — giữ tiền / giải ngân / hoàn tiền
- `CancellationExpiryService.cs` — BackgroundService tự động xử lý hủy đơn hết hạn

**Models:**
- `OrderTable.cs`, `OrderItem.cs`, `OrderStatusChange.cs`
- `ShippingInfo.cs`, `ReturnRequest.cs`
- `Payment.cs`, `FulfillmentStatus.cs`

**ViewModels:**
- `OrderViewModel.cs` — OrderListViewModel, OrderItemViewModel, OrderDetailViewModel

**Views:**
- `Views/Order/Index.cshtml`, `Detail.cshtml`, `ShippingLabel.cshtml`
- `Views/Order/_OrderRequests.cshtml`
- `Views/Home/OrderUpdates.cshtml`, `ReturnLabel.cshtml`
- `Views/Escrow/Balance.cshtml`

**Tests:**
- `Tests/OrderFulfillmentTests.cs` — xUnit tests (~143 dòng)

**Database:**
- `database/OrderFulfillment.sql` — schema mở rộng

---

### TV5 — Review & Dashboard (1 commit)

**Controllers:**
- `ReviewController.cs`
- `DashboardController.cs`

**Services:**
- `ReviewService.cs` — CRUD review, tính rating
- `DashboardService.cs` — thống kê doanh thu, đơn hàng (IMemoryCache)

**Models:**
- `Review.cs`, `Feedback.cs`, `SystemFeedback.cs`

**ViewModels:**
- `ReviewViewModel.cs`, `DashboardViewModel.cs`

**Views:**
- `Views/Dashboard/Index.cshtml`

---

## 3. Thống Kê Files Theo Module

| Module | Controllers | Services | ViewModels | Views |
|--------|------------|---------|-----------|-------|
| Auth/Store (TV1) | 2 | 3 | 3 | 5 |
| Product (TV2) | 3 | 3 | 1 | 7 |
| Inventory/Voucher (TV3) | 3 | 3 | 3 | 3 |
| Order/Shipping (TV4) | 2 | 4 | 1 | 7 |
| Review/Dashboard (TV5) | 2 | 2 | 2 | 1 |
| **Tổng** | **12** | **15** | **10** | **23** |

---

## 4. Timeline Đóng Góp

```
Tuần 1: TV1 thiết lập Auth + Store cơ bản
Tuần 2: TV2 implement Product CRUD + eBay fields cơ bản
         TV3 implement Inventory + Coupon
Tuần 3: TV4 implement Order + Shipping đầy đủ
         TV2 implement 6 eBay Business NV
Tuần 4: TV1 redesign UI (Home, Login, Register)
         TV2 BestOffer + Auction
         TV4 Escrow + Tests
Tuần 5: TV1 K8s deployment + DbSeeder
         TV2 fix bugs + sync
```

---

*⚠️ File này không commit lên Git — chỉ dùng nội bộ nhóm.*
