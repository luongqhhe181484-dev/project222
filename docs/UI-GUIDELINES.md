# Quy định Thiết kế Giao diện – SellerHub

> Tài liệu này áp dụng cho toàn bộ thành viên nhóm. Mọi giao diện phải tuân thủ các quy định dưới đây để đảm bảo tính nhất quán.

---

## 1. Framework & Thư viện

| Thư viện | Phiên bản | Ghi chú |
|----------|-----------|---------|
| Bootstrap | 5.3 | Framework CSS chính, **không dùng thêm framework CSS khác** |
| Bootstrap Icons | 1.11+ | Icon duy nhất được dùng (`bi bi-*`) |
| jQuery | 3.7+ | Chỉ dùng khi cần thiết, ưu tiên Fetch API |
| DataTables.net | 1.13+ | Chỉ dùng cho bảng có > 50 dòng |

---

## 2. Màu sắc

Toàn bộ màu được định nghĩa qua CSS variable trong `wwwroot/css/site.css`. **Không được hardcode màu hex trực tiếp trong file `.cshtml`.**

```css
:root {
    --sh-primary:      #0066CC;   /* Xanh dương – brand, nút chính, link */
    --sh-secondary:    #FF6600;   /* Cam – CTA, badge nổi bật */
    --sh-success:      #28A745;   /* Xanh lá – thành công */
    --sh-danger:       #DC3545;   /* Đỏ – lỗi, xoá, cảnh báo nguy hiểm */
    --sh-warning:      #FFC107;   /* Vàng – cảnh báo */
    --sh-info:         #17A2B8;   /* Xanh nhạt – thông tin */
    --sh-bg:           #F8F9FA;   /* Nền trang */
    --sh-text:         #212529;   /* Màu chữ chính */
    --sh-text-muted:   #6C757D;   /* Chữ phụ, placeholder */
    --sh-border:       #DEE2E6;   /* Đường viền */
    --sh-sidebar-bg:   #1A1D21;   /* Nền sidebar */
    --sh-sidebar-text: #ADB5BD;   /* Chữ trong sidebar */
    --sh-card-shadow:  0 2px 8px rgba(0,0,0,0.08);
}
```

### Màu trạng thái đơn hàng / sản phẩm

| Trạng thái | Badge class | Ý nghĩa |
|------------|-------------|---------|
| Chờ xác nhận | `badge bg-warning text-dark` | Đơn mới |
| Đang giao | `badge bg-primary` | Đã xác nhận, đang vận chuyển |
| Thành công | `badge bg-success` | Giao thành công |
| Thất bại | `badge bg-danger` | Giao thất bại |
| Đã huỷ | `badge bg-secondary` | Đã huỷ |
| Tạm ẩn | `badge bg-warning text-dark` | Sản phẩm bị ẩn |
| Đang bán | `badge bg-success` | Sản phẩm đang hiển thị |

---

## 3. Typography

```css
font-family: system-ui, -apple-system, 'Segoe UI', Roboto, sans-serif;
```

| Phần tử | Font size | Font weight |
|---------|-----------|-------------|
| Tiêu đề trang (h1) | 24px | 700 |
| Tiêu đề section (h2) | 20px | 600 |
| Tiêu đề card (h5) | 16px | 600 |
| Nội dung Dashboard | 14px | 400 |
| Nội dung Public page | 16px | 400 |
| Chữ phụ / nhãn | 12px | 400 |

---

## 4. Layout Seller Dashboard

```
┌─────────────────────────────────────────────────────────┐
│  SIDEBAR (220px)  │           TOP BAR                   │
│  ─────────────    │  ─────────────────────────────────  │
│  Logo SellerHub   │  Tên cửa hàng  🔔  Avatar ▾        │
│                   ├─────────────────────────────────────┤
│  📊 Dashboard     │  Breadcrumb: Dashboard > Sản phẩm  │
│  📦 Sản phẩm      │                                     │
│  📋 Đơn hàng      │  ┌──────┐ ┌──────┐ ┌──────┐ ┌────┐ │
│  🏪 Tồn kho       │  │Stats │ │Stats │ │Stats │ │... │ │
│  🎟️  Voucher       │  └──────┘ └──────┘ └──────┘ └────┘ │
│  ⭐ Đánh giá      │                                     │
│  📈 Báo cáo       │  Nội dung chính                     │
│  ⚠️  Khiếu nại     │                                     │
│                   │                                     │
│  ─────────────    │                                     │
│  ⚙️  Cài đặt       │                                     │
└───────────────────┴─────────────────────────────────────┘
```

### Quy tắc layout
- Sidebar **cố định** (position: fixed), không cuộn theo trang
- Top bar cao **56px**, có shadow nhẹ
- Content area có padding `24px`
- Breadcrumb bắt buộc trên mọi trang con
- Trên mobile (< 768px): sidebar ẩn, dùng **offcanvas**
- Trên tablet (768–1024px): sidebar thu gọn, chỉ hiện icon

---

## 5. Component Standards

### 5.1 Buttons

```html
<!-- Hành động chính -->
<button class="btn btn-primary">
    <i class="bi bi-plus-lg me-1"></i> Thêm sản phẩm
</button>

<!-- Hành động nguy hiểm -->
<button class="btn btn-danger">
    <i class="bi bi-trash me-1"></i> Xoá
</button>

<!-- Hành động phụ -->
<button class="btn btn-outline-secondary">
    <i class="bi bi-pencil me-1"></i> Chỉnh sửa
</button>

<!-- Nút nhỏ trong bảng -->
<button class="btn btn-sm btn-outline-primary">Chi tiết</button>
```

**Quy tắc:**
- Nút luôn có **icon + text**, không dùng icon đơn lẻ (trừ tooltip rõ ràng)
- Disable và hiện spinner khi đang xử lý
- Không đặt 2 nút `btn-danger` cạnh nhau

### 5.2 Cards

```html
<div class="card border-0 shadow-sm">
    <div class="card-body">
        <h6 class="card-subtitle text-muted mb-1">Doanh thu tháng</h6>
        <h4 class="card-title fw-bold mb-0">12,500,000 ₫</h4>
    </div>
</div>
```

### 5.3 Stats Cards (Dashboard)

```html
<div class="col-md-3">
    <div class="card border-0 shadow-sm">
        <div class="card-body d-flex align-items-center gap-3">
            <div class="p-3 rounded-3 bg-primary bg-opacity-10">
                <i class="bi bi-currency-exchange text-primary fs-4"></i>
            </div>
            <div>
                <div class="text-muted small">Doanh thu tháng</div>
                <div class="fs-5 fw-bold">12,500,000 ₫</div>
                <div class="text-success small">
                    <i class="bi bi-arrow-up"></i> +12% so tháng trước
                </div>
            </div>
        </div>
    </div>
</div>
```

### 5.4 Tables

```html
<div class="table-responsive">
    <table class="table table-hover table-striped align-middle mb-0">
        <thead class="table-light">
            <tr>
                <th>Tên sản phẩm</th>
                <th>Giá</th>
                <th>Tồn kho</th>
                <th>Trạng thái</th>
                <th class="text-end">Thao tác</th>
            </tr>
        </thead>
        <tbody>
            <tr>
                <td>...</td>
                <td>...</td>
                <td>...</td>
                <td><span class="badge bg-success">Đang bán</span></td>
                <td class="text-end">
                    <button class="btn btn-sm btn-outline-primary me-1">Sửa</button>
                    <button class="btn btn-sm btn-outline-danger">Xoá</button>
                </td>
            </tr>
        </tbody>
    </table>
</div>
```

**Quy tắc bảng:**
- Luôn bọc trong `div.table-responsive`
- Cột thao tác (action) luôn **căn phải** (`text-end`)
- Phân trang khi > 20 dòng (Bootstrap Pagination hoặc DataTables)
- Không để bảng quá 7 cột trên desktop

### 5.5 Forms

```html
<div class="mb-3">
    <label for="productName" class="form-label fw-semibold">
        Tên sản phẩm <span class="text-danger">*</span>
    </label>
    <input type="text" class="form-control" id="productName"
           name="Name" placeholder="VD: Áo thun cotton unisex">
    <span asp-validation-for="Name" class="text-danger small"></span>
</div>
```

**Quy tắc form:**
- Label luôn **đặt trên** input, không dùng placeholder thay label
- Trường bắt buộc đánh dấu `*` màu đỏ
- Thông báo lỗi validation hiện ngay dưới input (`text-danger small`)
- Submit button disable + spinner khi đang gửi
- Form có nhiều bước dùng card với tiêu đề section rõ ràng

### 5.6 Upload Ảnh

```html
<div class="mb-3">
    <label class="form-label fw-semibold">
        Ảnh sản phẩm <span class="text-danger">*</span>
    </label>
    <div class="upload-area border rounded-3 p-4 text-center bg-light"
         id="uploadArea">
        <i class="bi bi-cloud-upload fs-2 text-muted"></i>
        <p class="text-muted mb-2">Kéo thả ảnh vào đây hoặc</p>
        <label class="btn btn-outline-primary btn-sm" for="productImages">
            Chọn ảnh
        </label>
        <input type="file" id="productImages" class="d-none"
               accept="image/jpeg,image/png,image/webp" multiple>
    </div>
    <div id="imagePreview" class="d-flex flex-wrap gap-2 mt-2"></div>
    <div class="form-text">Tối đa 5 ảnh · JPG, PNG, WebP · Mỗi ảnh ≤ 5MB</div>
</div>
```

### 5.7 Flash Messages (Alert)

Dùng **TempData** trong Controller, hiển thị qua `Views/Shared/_Alert.cshtml`:

```csharp
// Controller
TempData["Success"] = "Đăng sản phẩm thành công!";
TempData["Error"]   = "Đã có lỗi xảy ra, vui lòng thử lại.";
TempData["Warning"] = "Sản phẩm sắp hết hàng!";
```

```html
<!-- _Alert.cshtml -->
@if (TempData["Success"] != null)
{
    <div class="alert alert-success alert-dismissible fade show" role="alert">
        <i class="bi bi-check-circle-fill me-2"></i>@TempData["Success"]
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    </div>
}
```

### 5.8 Empty State

Khi danh sách rỗng, hiển thị empty state thay vì bảng trống:

```html
<div class="text-center py-5">
    <i class="bi bi-inbox fs-1 text-muted"></i>
    <h6 class="mt-3 text-muted">Chưa có sản phẩm nào</h6>
    <p class="text-muted small">Bắt đầu bằng cách đăng sản phẩm đầu tiên của bạn.</p>
    <a href="/Product/Create" class="btn btn-primary mt-2">
        <i class="bi bi-plus-lg me-1"></i> Đăng sản phẩm
    </a>
</div>
```

---

## 6. Loading & Feedback

```javascript
// Disable nút submit khi đang xử lý
document.querySelectorAll('form').forEach(form => {
    form.addEventListener('submit', function () {
        const btn = this.querySelector('[type="submit"]');
        if (!btn) return;
        btn.disabled = true;
        btn.dataset.originalText = btn.innerHTML;
        btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span>Đang xử lý...';
    });
});
```

---

## 7. Responsive

| Breakpoint | Kích thước | Hành vi sidebar |
|------------|------------|-----------------|
| xs / sm | < 768px | Ẩn hoàn toàn, dùng offcanvas |
| md | 768–1024px | Thu gọn (chỉ icon, 60px) |
| lg / xl | > 1024px | Full sidebar (220px) |

**Quy tắc responsive:**
- Dùng class Bootstrap grid: `col-12 col-md-6 col-lg-4`
- Ảnh sản phẩm: `img-fluid` + `object-fit: cover`
- Bảng: luôn bọc `div.table-responsive`
- Font size không dùng đơn vị `px` cố định, dùng `rem` hoặc class Bootstrap

---

## 8. Accessibility

- Mọi `<img>` phải có thuộc tính `alt`
- Icon decorative: `aria-hidden="true"`
- Màu nền + chữ đảm bảo tương phản tối thiểu **4.5:1**
- Input phải có `<label>` liên kết (`for` ↔ `id`)
- Nút chỉ có icon cần `title` hoặc `aria-label`

---

## 9. Hiệu suất

- Ảnh sản phẩm: `loading="lazy"` + format **WebP** ưu tiên
- Danh sách > 20 items: **phân trang server-side**
- Dashboard stats: **cache 5 phút** (IMemoryCache)
- Không nhúng CSS/JS inline trong `.cshtml` (trừ trường hợp đặc biệt)
- Bundle & minify JS/CSS trước khi deploy

---

## 10. Checklist trước khi merge UI

- [ ] Giao diện hiển thị đúng trên Chrome, Edge
- [ ] Responsive ổn trên màn hình 375px (mobile) và 1280px (desktop)
- [ ] Không có lỗi console (JS errors)
- [ ] Empty state có khi danh sách rỗng
- [ ] Loading state có trên các nút submit
- [ ] Flash message hiển thị sau action thành công/thất bại
- [ ] Màu sắc dùng CSS variable, không hardcode hex
- [ ] Tất cả `<img>` có `alt`
