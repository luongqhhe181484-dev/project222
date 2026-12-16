# Báo Cáo Tổng Thể Dự Án — SellerHub

> **Môn học:** PRN222 — Network Programming  
> **Trường:** FPT University  
> **Nhóm:** 5 thành viên  
> **Ngày cập nhật:** 2026-12-16

---

## 1. Tổng Quan Dự Án

| Mục | Thông tin |
|-----|-----------|
| **Tên dự án** | SellerHub — Clone eBay Seller Hub |
| **Mục tiêu** | Xây dựng nền tảng bán hàng trực tuyến mô phỏng nghiệp vụ eBay |
| **Tech Stack** | ASP.NET Core 9 MVC + EF Core 9 + SQL Server + Bootstrap 5.3 |
| **Repository** | github.com/luongqhhe181484-dev/project222 |
| **Tổng commits** | 136 commits |
| **Tổng files** | ~90 files `.cs` + Views + SQL |

---

## 2. Kiến Trúc Hệ Thống

```
SellerHub
├── Controllers/          14 controllers (MVC)
├── Models/               15 entity models (EF Core)
├── Services/             15 business services
├── ViewModels/           11 view models
├── Views/                Razor views (.cshtml)
├── database/             SQL schema + migration scripts
├── k8s/                  Kubernetes deployment config
├── Tests/                xUnit unit tests
└── wwwroot/              CSS, JS, Images
```

### Luồng xử lý chính

```
Browser → Middleware Pipeline → Controller → Service → EF Core → SQL Server
                ↓
        (Auth Cookie, Session, Rate Limiter, Logging)
```

---

## 3. Phân Công Công Việc

| TV | MSSV | GitHub | Phụ trách | Commits |
|----|------|--------|-----------|---------|
| TV1 | HE181484 | luongqhhe181484-dev | Auth, Store, UI | 21 |
| TV2 | HE181416 | taido12358 | Product, eBay NV | 44 |
| TV3 | HE187063 | Trungkomono | Inventory, Voucher, Dispute | 29 |
| TV4 | — | minhchn103 | Order, Shipping, Escrow | 41 |
| TV5 | HE180847 | anhvdhe180847 | Review, Dashboard, Report | 1 |
| **Tổng** | | | | **136** |

---

## 4. Tính Năng Đã Hoàn Thành

### TV1 — Auth & Store
- Đăng ký tài khoản Seller (form multi-step)
- Đăng nhập bằng Email / Username / Số điện thoại
- Mật khẩu băm PBKDF2 (ASP.NET Core Identity PasswordHasher)
- Quản lý thông tin gian hàng (Store Profile)
- Trang Public Store hiển thị cho người mua
- Redesign UI: Home page (Mavio theme), Login, RegisterSeller
- DbSeeder: tự động seed tài khoản mẫu khi khởi động
- Kubernetes deployment config (3 replicas, Rolling Update)

### TV2 — Product Management
- CRUD sản phẩm đầy đủ (tạo, sửa, xóa, ẩn/hiện)
- 3 hình thức bán: BuyItNow, Auction, BestOffer
- Upload ảnh (validate MIME, giới hạn 5MB/ảnh)
- Phân trang + tìm kiếm + lọc trạng thái
- **NV1** Anti-Off-eBay: chặn SĐT/email/URL/mạng xã hội trong mô tả
- **NV2** Promoted Listings: Ad rate 0–20%, badge "Promoted X%"
- **NV3** Shipping: FreeShipping / FlatRate / LocalPickup
- **NV4** Immediate Payment: bắt buộc thanh toán ngay (BuyItNow)
- **NV5** Listing Duration: Good 'Til Canceled 30 ngày, tab Ended, Relist
- **NV6** QuantitySold: đếm từ OrderItems, hiển thị "X đã bán"
- BestOffer: AutoAccept / AutoDecline theo % giá niêm yết
- Auction: duration dropdown, block sửa khi có bids
- Rate Limiting: chống spam tạo sản phẩm (5 lần/phút)

### TV3 — Inventory & Voucher
- Quản lý tồn kho: xem, cập nhật số lượng
- Cảnh báo hàng sắp hết (< 5) và hết hàng
- Tạo và quản lý Coupon (mã giảm giá)
- Validate mã coupon khi mua
- Quản lý Dispute (khiếu nại đơn hàng)

### TV4 — Order & Shipping
- Vòng đời đơn hàng: AwaitingPayment → Pending → Confirmed → Shipping → Delivered
- Tách đơn theo cửa hàng (mixed-cart)
- Mã vận đơn, in Shipping Label
- Hủy đơn: yêu cầu → xử lý → tự động hết hạn sau 3 ngày (BackgroundService)
- Trả hàng: yêu cầu → chấp thuận → InTransit → Received
- Escrow: giữ tiền (Held) → Released sau 3 ngày giao thành công / Frozen khi có khiếu nại
- xUnit tests cho OrderFulfillment
- Webhook ShippingEvents

### TV5 — Review & Dashboard
- Đánh giá sản phẩm (Review/Rating)
- Dashboard: doanh thu tháng, số đơn theo trạng thái
- Báo cáo thống kê (Report)
- Cache dashboard với IMemoryCache

---

## 5. Các Kỹ Thuật PRN222 Đã Áp Dụng

| Kỹ thuật | Nơi áp dụng |
|----------|-------------|
| HTTP/HTTPS | ASP.NET Core MVC, toàn bộ request pipeline |
| Cookie Authentication | Program.cs — AddCookie, 8h expire |
| Session | Program.cs — AddSession, 4h timeout |
| Rate Limiting | PartitionedRateLimiter — FixedWindow 60 req/phút |
| Background Service | CancellationExpiryService — PeriodicTimer 5 phút |
| Data Protection | PersistKeysToFileSystem — sync key giữa các pod |
| Health Check | /health endpoint — Kubernetes/Load Balancer |
| Dependency Injection | AddScoped<> — 13 services |
| Async/Await | Toàn bộ Service layer |
| SemaphoreSlim | Thread-safe ghi log file (Program.cs) |
| IMemoryCache | Cache dashboard stats theo sellerId |
| IDbContextFactory | DbContextFactory — tránh race condition multi-thread |
| Middleware | Custom error logging + X-Served-By header |
| Kubernetes | 3 replicas, RollingUpdate, Zero Downtime Deploy |

---

## 6. Database Schema

**Tổng bảng:** 15 bảng

```
User, Store, Address
Product, Category, Inventory
OrderTable, OrderItem, OrderStatusChange
Payment, ShippingInfo, ReturnRequest, FulfillmentStatus
BestOffer, Bid
Review, Dispute, Coupon, Message, Feedback, SystemFeedback
```

---

## 7. Quy Trình Git

- **Branch chính:** `main` (production)
- **Branch phát triển:** `develop`
- **Quy trình:** feature branch → PR → review → merge develop → PR → main
- **Tổng PR:** ≥ 59 pull requests

---

## 8. Hướng Dẫn Chạy Demo

```bash
# 1. Restore & Build
dotnet restore
dotnet build

# 2. Chạy ứng dụng (SQL Server cần chạy trên localhost:1433)
dotnet run

# 3. Truy cập
http://localhost:5000
```

**Tài khoản demo:**
| Username | Password | Role |
|----------|----------|------|
| nguyenseller | Password@123 | VerifiedSeller |
| (xem DbSeeder) | | |

> **Lưu ý:** Cần role `VerifiedSeller` (không phải `Seller`) để tạo sản phẩm.

---

*⚠️ File này không commit lên Git — chỉ dùng nội bộ nhóm.*
