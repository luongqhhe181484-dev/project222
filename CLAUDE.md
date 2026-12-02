# SellerHub – CLAUDE.md

> Đây là file chỉ dẫn chính cho Claude Code. Đọc toàn bộ trước khi bắt đầu bất kỳ task nào.

## Dự án
- **Tên:** SellerPlatform (SellerHub)
- **Stack:** ASP.NET Core 9 MVC + EF Core + SQL Server
- **Repo:** https://github.com/luongqhhe181484-dev/project222
- **Mô tả:** Nền tảng bán hàng cho seller – quản lý sản phẩm, đơn hàng, tồn kho, voucher, báo cáo

---

## ⚡ Workflow Làm Việc

### Trước khi bắt đầu task
```bash
git fetch origin
git log HEAD..origin/main --oneline   # kiểm tra main có commit mới không
git status                             # đảm bảo working tree sạch
```
Nếu `main` có commit mới → merge/rebase vào branch hiện tại trước khi làm.

### Trong khi làm
- Mỗi task = 1 branch riêng (xem quy tắc branch bên dưới)
- Ghi log vào `.claude/logs/tasks/<task-name>.md` khi hoàn thành

### Sau khi hoàn thành task
1. Test thủ công tính năng vừa làm
2. `git add <files>` (không dùng `git add -A` không kiểm soát)
3. `git commit -m "<type>: mô tả ngắn"`
4. `git push origin <branch-name>`
5. Nhắc tạo Pull Request nếu chưa có

> **KHÔNG** thêm dòng `Co-Authored-By: Claude` vào commit message.

---

## 🌿 Quy tắc Quản lý Branch

### Nhánh chính
| Branch | Mục đích |
|--------|----------|
| `main` | Production – **không commit trực tiếp** |
| `develop` | Integration – base cho mọi feature branch |

### Nhánh tính năng
```
feature/<tên-tính-năng>   # tính năng mới     vd: feature/product-upload
fix/<tên-lỗi>             # sửa lỗi           vd: fix/order-status-update
hotfix/<tên>              # sửa khẩn từ main  vd: hotfix/login-crash
release/<version>         # chuẩn bị release  vd: release/v1.0.0
chore/<tên>               # cấu hình, cleanup vd: chore/update-nuget
```

### Quy tắc bắt buộc
- Luôn tạo branch từ `develop`, không phải `main`
- Branch name: lowercase, dùng dấu gạch ngang, không dấu tiếng Việt
- Xóa branch sau khi merge: `git branch -d <branch>`
- Pull Request: feature → develop; develop → main (qua review)
- Không force push lên `main` hoặc `develop`

### Commit Convention
```
feat:     tính năng mới
fix:      sửa lỗi
chore:    cấu hình, dọn dẹp
docs:     tài liệu
style:    format, không thay đổi logic
refactor: tái cấu trúc
test:     thêm/sửa test
perf:     cải thiện hiệu suất
ci:       CI/CD pipeline
```

---

## 🎨 Quy tắc Giao diện (UI Rules)

### Framework
- Bootstrap 5.3 – không dùng thư viện CSS khác
- Responsive: mobile-first, breakpoints chuẩn Bootstrap
- Icon: Bootstrap Icons (`bi bi-*`)

### Màu sắc hệ thống
```css
--color-primary:    #0066CC;   /* xanh dương – brand, link, button chính */
--color-secondary:  #FF6600;   /* cam – CTA, badge, highlight */
--color-success:    #28A745;
--color-danger:     #DC3545;
--color-warning:    #FFC107;
--color-bg:         #F8F9FA;
--color-text:       #212529;
--color-border:     #DEE2E6;
```
Định nghĩa trong `wwwroot/css/site.css`. Không hardcode màu trực tiếp vào view.

### Typography
- Font: `system-ui, -apple-system, 'Segoe UI', sans-serif`
- Dashboard: font-size 14px
- Public page: font-size 16px
- Heading: `font-weight: 600`

### Layout Dashboard Seller
```
+--Sidebar (220px fixed)--+--Top Bar--+
|  Logo                   | Store name, avatar, bell |
|  > Dashboard            +----Content Area-----------+
|  > Products             | Breadcrumb                |
|  > Orders               | Stats Cards (4 col)       |
|  > Inventory            | Main content              |
|  > Vouchers             |                           |
|  > Reviews              |                           |
|  > Reports              |                           |
|  > Disputes             +---------------------------+
+-------------------------+
```

### Component Standards
| Component | Class |
|-----------|-------|
| Card | `card shadow-sm border-0` |
| Button chính | `btn btn-primary` |
| Button nguy hiểm | `btn btn-danger` |
| Button outline | `btn btn-outline-secondary` |
| Table | `table table-hover table-striped align-middle` |
| Badge trạng thái | `badge bg-{success/warning/danger/secondary}` |
| Alert flash | TempData → `Views/Shared/_Alert.cshtml` |
| Spinner | `<span class="spinner-border spinner-border-sm">` khi submit |

### Form Rules
- Label luôn đặt trên input (không inline)
- Placeholder mô tả format, không làm thay label
- Validation: hiển thị `<span asp-validation-for>` dưới input
- File upload: preview ảnh ngay sau khi chọn (JS)
- Submit button: disabled trong khi đang gửi, hiện spinner

### Hiệu suất UI
- Lazy load ảnh sản phẩm: `loading="lazy"`
- Phân trang khi danh sách > 20 items
- Dùng DataTables cho bảng lớn
- Dashboard stats cards: cache server-side 5 phút

---

## 🏗️ Quy tắc Code

### Cấu trúc thư mục
```
Controllers/     – thin controllers, chỉ xử lý HTTP
Services/        – business logic, inject qua DI
Models/          – EF Core entities
ViewModels/      – dữ liệu truyền vào View (tạo thư mục này)
Views/           – Razor views theo controller
wwwroot/         – static files
```

### Naming
- Controller: `{Name}Controller.cs`
- Service interface: `I{Name}Service.cs` → `Services/I{Name}Service.cs`
- Service impl: `{Name}Service.cs` → `Services/{Name}Service.cs`
- ViewModel: `{Name}ViewModel.cs` → `ViewModels/{Name}ViewModel.cs`

### Security
- `[Authorize(Roles = "Seller")]` trên mọi controller seller
- Anti-forgery token: `@Html.AntiForgeryToken()` trong mọi POST form
- Validate input server-side (DataAnnotations + FluentValidation nếu cần)
- Upload ảnh: kiểm tra MIME type + max 5MB + lưu `wwwroot/uploads/products/`
- Chỉ seller đã xác minh (`IsVerified = true`) mới được đăng sản phẩm

### Logging lỗi
- Dùng `ILogger<T>` inject vào controller/service
- Log khi: đăng sản phẩm thất bại, lỗi thanh toán, lỗi upload
- Format: `[{timestamp}] {level} {controller}.{action}: {message}`

---

## 📁 Logging & Đồng bộ AI

### Mục đích
Các session AI làm việc độc lập – log giúp AI phiên sau biết đã làm gì.

### Cấu trúc
```
.claude/
  logs/
    sessions/   – log theo phiên làm việc (1 file/session)
    tasks/      – log theo task (1 file/task)
  skills/       – skill files cho Claude Code
  rules/        – rule files chi tiết
```

### Khi nào ghi log
- **Session log** (`.claude/logs/sessions/YYYY-MM-DD_<topic>.md`): ghi khi bắt đầu và kết thúc phiên
- **Task log** (`.claude/logs/tasks/<task-name>.md`): ghi khi hoàn thành 1 task

### Format task log
```markdown
# Task: <tên task>
Date: YYYY-MM-DD
Branch: feature/<name>
Status: completed | in-progress | blocked

## Đã làm
- ...

## Files thay đổi
- Controllers/ProductController.cs
- ...

## Commit
<commit hash>

## Chú ý cho AI phiên sau
- ...
```
