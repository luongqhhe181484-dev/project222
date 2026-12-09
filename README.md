# SellerHub – Seller Center

> Nền tảng quản lý bán hàng dành cho người bán (Seller) – Đồ án môn Lập trình Web, Nhóm 2.

---

## Giới thiệu

**SellerHub** là hệ thống quản lý bán hàng toàn diện cho phép người bán:
- Đăng ký & quản lý cửa hàng
- Đăng bán và quản lý sản phẩm
- Xử lý đơn hàng và vận chuyển
- Tạo chương trình voucher, mã giảm giá
- Xem báo cáo doanh số theo tuần/tháng
- Phản hồi đánh giá và xử lý khiếu nại

---

## Tech Stack

| Thành phần | Công nghệ |
|------------|-----------|
| Backend | ASP.NET Core 9 MVC |
| ORM | Entity Framework Core 9 |
| Database | SQL Server |
| Frontend | Bootstrap 5.3 + Bootstrap Icons |
| Container | Docker + Docker Compose |
| Reverse Proxy | Nginx |
| Orchestration | Kubernetes (K8s) |
| CI/CD | GitHub Actions + Jenkins |
| Load Test | JMeter |

---

## Thành viên nhóm

| Thành viên | GitHub | Phụ trách |
|------------|--------|-----------|
| Lương (TV1 – Trưởng nhóm) | [@luongqhhe181484-dev](https://github.com/luongqhhe181484-dev) | Auth, Store, CI/CD, Jira |
| Tài (TV2) | [@taido12358](https://github.com/taido12358) | Đăng sản phẩm, Rate limit, Log |
| Nhật Minh (TV3) | [@minhchn103](https://github.com/minhchn103) | Tồn kho, Voucher, JMeter |
| Quang Trung (TV4) | [@Trungkomono](https://github.com/Trungkomono) | Đơn hàng, Vận chuyển, K8s |
| Đức Anh (TV5) | — | Review, Feedback, Báo cáo |

---

## Milestones & Tiến độ

| Milestone | Nội dung | Deadline |
|-----------|----------|----------|
| M1 | Auth & Store Setup | 04/12/2026 |
| M2 | Product Management | 06/12/2026 |
| M3 | Order Management | 08/12/2026 |
| M4 | Marketing & Vouchers | 09/12/2026 |
| M5 | Reviews & Feedback | 10/12/2026 |
| M6 | Analytics & Dashboard | 11/12/2026 |
| M7 | Security & Performance | 12/12/2026 |
| M8 | DevOps & Infrastructure | 13/12/2026 |

---

## Cấu trúc dự án

```
SellerPlatform/
├── Controllers/          # HTTP request handlers
├── Services/             # Business logic
├── Models/               # EF Core entities
├── ViewModels/           # Dữ liệu truyền vào View
├── Views/                # Razor views
│   ├── Account/          # Đăng nhập, hồ sơ
│   ├── Product/          # Sản phẩm
│   ├── Order/            # Đơn hàng
│   ├── Inventory/        # Tồn kho
│   ├── Coupon/           # Voucher
│   ├── Review/           # Đánh giá
│   ├── Dashboard/        # Thống kê
│   ├── Dispute/          # Khiếu nại
│   ├── Store/            # Hồ sơ cửa hàng
│   └── Shared/           # Layout, Header, Footer
├── wwwroot/              # Static files (CSS, JS, uploads)
├── database/             # SQL scripts
├── k8s/                  # Kubernetes manifests
├── nginx/                # Nginx config
├── .claude/              # Claude Code config (skills, rules, logs)
├── Dockerfile
└── docker-compose.yml
```

---

## Chạy dự án (Local)

### Yêu cầu
- .NET 9 SDK
- SQL Server (hoặc Docker)

### Các bước

```bash
# 1. Clone repo
git clone https://github.com/luongqhhe181484-dev/project222.git
cd project222

# 2. Cấu hình connection string trong appsettings.json
# "DefaultConnection": "Server=...;Database=SellerHub;..."

# 3. Database mới: chạy database/CloneEbayDB.sql bằng SSMS
# Database đã tồn tại: chạy database/OrderFulfillment.sql

# 4. Chạy ứng dụng
dotnet run
```

### Kiểm thử chức năng đơn hàng

- Database đã có dữ liệu: chọn CloneEbayDB trong SSMS và chạy database/OrderFulfillment.sql. Không chạy lại script tạo database.
- Dữ liệu mẫu tùy chọn: chạy database/SampleOrders.sql trên database thử nghiệm đã có tài khoản mẫu.
- Seller: lọc đơn chờ xác nhận, xác nhận, in phiếu, giao hàng và chọn kết quả. Kiểm tra ghi chú và lịch sử.
- Buyer: đăng nhập và mở Theo dõi đơn hàng để xem thông báo nội bộ.
- Khiếu nại: phản hồi, giải quyết hoặc từ chối; không sửa trạng thái đã kết thúc.

### Chạy bằng Docker

```bash
docker-compose up --build
```

---

## Quy tắc Git

```
main      ← production, không commit trực tiếp
develop   ← integration branch
feature/* ← tính năng mới (tạo từ develop)
fix/*     ← sửa lỗi
hotfix/*  ← sửa khẩn từ main
```

**Commit convention:**
```
feat:     tính năng mới
fix:      sửa lỗi
chore:    cấu hình, dọn dẹp
docs:     tài liệu
refactor: tái cấu trúc
perf:     cải thiện hiệu suất
ci:       CI/CD
```

---

## Links

- [Issues](https://github.com/luongqhhe181484-dev/project222/issues)
- [Milestones](https://github.com/luongqhhe181484-dev/project222/milestones)
- [Projects](https://github.com/luongqhhe181484-dev/project222/projects)
