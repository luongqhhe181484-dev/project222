# Task: Product Management – Quản lý sản phẩm
Date: 2026-12-03
Branch: feature/product-management
Status: completed

## Đã làm
- IProductService + ProductService: CRUD sản phẩm, upload ảnh, toggle ẩn/hiện
- ProductViewModel (form) + ProductListRow (danh sách)
- ProductController: Index (search + pagination), Create, Edit, ToggleHide, Delete
- Views/Product/Index.cshtml: grid cards + search bar + phân trang
- Views/Product/Create.cshtml: form đăng SP với preview ảnh, toggle đấu giá
- Views/Product/Edit.cshtml: form sửa SP, xóa ảnh cũ, thêm ảnh mới
- Đăng ký IProductService vào DI container

## Files thay đổi
- Controllers/ProductController.cs (mới)
- Services/IProductService.cs (mới)
- Services/ProductService.cs (mới)
- ViewModels/ProductViewModel.cs (mới)
- Views/Product/Index.cshtml (mới)
- Views/Product/Create.cshtml (mới)
- Views/Product/Edit.cshtml (mới)
- Program.cs (cập nhật: đăng ký service)

## Chú ý cho AI phiên sau
- Ảnh lưu ở wwwroot/uploads/products/, đường dẫn lưu DB dạng "/uploads/products/{guid}.ext"
- Nhiều ảnh lưu phân cách bằng ';' trong cột Product.Images
- Tồn kho: 1 record Inventory per Product (sum nếu có nhiều)
- Rate limiting: "create-product" áp dụng cho Create action (5 lần/phút/seller)
- Toggle ẩn: thêm prefix "[ẨN] " vào Title (không dùng cột riêng)
- Phân trang: 20 sản phẩm/trang
