# UI Rules – SellerHub

## 1. Framework & Dependencies
- Bootstrap 5.3 (đã có, không thêm CSS framework khác)
- Bootstrap Icons 1.11+ cho icon
- jQuery (nếu cần AJAX, dùng Fetch API ưu tiên hơn)
- DataTables.net cho bảng lớn (> 50 rows)

## 2. Màu sắc
Định nghĩa CSS variable trong `wwwroot/css/site.css`:
```css
:root {
  --sh-primary:    #0066CC;
  --sh-secondary:  #FF6600;
  --sh-success:    #28A745;
  --sh-danger:     #DC3545;
  --sh-warning:    #FFC107;
  --sh-bg:         #F8F9FA;
  --sh-text:       #212529;
  --sh-border:     #DEE2E6;
  --sh-sidebar-bg: #1A1D21;
  --sh-sidebar-text: #ADB5BD;
}
```
**Không hardcode màu hex trong Razor view.**

## 3. Layout Seller Dashboard
```html
<div class="d-flex" id="seller-wrapper">
  <!-- Sidebar -->
  <nav id="sidebar" class="sidebar d-flex flex-column flex-shrink-0 p-3">
    <!-- Logo + nav links -->
  </nav>
  
  <!-- Main content -->
  <div id="page-content" class="flex-grow-1">
    <!-- Topbar -->
    <nav class="topbar navbar navbar-expand ...">
      <!-- Store name, notifications, avatar -->
    </nav>
    
    <!-- Content -->
    <main class="p-4">
      <!-- Breadcrumb -->
      <!-- Stats cards (nếu là Dashboard) -->
      <!-- Main content -->
    </main>
  </div>
</div>
```

## 4. Stats Cards (Dashboard)
```html
<div class="row g-3 mb-4">
  <div class="col-md-3">
    <div class="card shadow-sm border-0">
      <div class="card-body d-flex align-items-center">
        <div class="icon-box bg-primary-soft me-3">
          <i class="bi bi-currency-dollar text-primary fs-4"></i>
        </div>
        <div>
          <div class="text-muted small">Doanh thu tháng</div>
          <div class="fs-5 fw-bold">12,500,000 ₫</div>
        </div>
      </div>
    </div>
  </div>
  <!-- repeat for Orders, Products, Rating -->
</div>
```

## 5. Bảng dữ liệu
```html
<table class="table table-hover table-striped align-middle">
  <thead class="table-light">
    <tr>
      <th>Cột 1</th>
      ...
    </tr>
  </thead>
  <tbody>...</tbody>
</table>
<!-- Phân trang Bootstrap nếu > 20 rows -->
```

## 6. Form Upload Ảnh
```html
<div class="mb-3">
  <label class="form-label fw-semibold">Ảnh sản phẩm</label>
  <input type="file" class="form-control" id="productImages" 
         name="Images" accept="image/*" multiple>
  <div id="image-preview" class="d-flex flex-wrap gap-2 mt-2"></div>
  <div class="form-text">Tối đa 5 ảnh, mỗi ảnh không quá 5MB</div>
</div>
```

## 7. Trạng thái đơn hàng (Badge)
```html
<!-- Chờ xác nhận -->
<span class="badge bg-warning text-dark">Chờ xác nhận</span>
<!-- Đang giao -->
<span class="badge bg-primary">Đang giao</span>
<!-- Thành công -->
<span class="badge bg-success">Thành công</span>
<!-- Thất bại / Hoàn trả -->
<span class="badge bg-danger">Thất bại</span>
<!-- Đã hủy -->
<span class="badge bg-secondary">Đã hủy</span>
```

## 8. Flash Messages (Alert)
Dùng TempData trong Controller:
```csharp
TempData["Success"] = "Đăng sản phẩm thành công!";
TempData["Error"] = "Đã có lỗi xảy ra.";
```
Hiển thị qua `Views/Shared/_Alert.cshtml` include trong `_Layout.cshtml`.

## 9. Loading State
```javascript
// Disable button khi submit form
document.querySelector('form').addEventListener('submit', function() {
  const btn = this.querySelector('[type=submit]');
  btn.disabled = true;
  btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span>Đang xử lý...';
});
```

## 10. Responsive Breakpoints
- Mobile (< 768px): sidebar ẩn, dùng offcanvas
- Tablet (768–1024px): sidebar thu gọn (icon only)
- Desktop (> 1024px): sidebar full
