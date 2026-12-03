# Task: Dashboard – Tổng quan Seller
Date: 2026-12-03
Branch: feature/dashboard
Status: completed

## Đã làm
- DashboardController: query stats từ DB, cache 60s theo SlidingExpiration
- DashboardViewModel + RecentOrderRow (POCO, không dùng navigation entity)
- Views/Dashboard/Index.cshtml: 4 stat cards + bảng 10 đơn hàng gần nhất

## Files thay đổi
- Controllers/DashboardController.cs (mới)
- ViewModels/DashboardViewModel.cs (mới)
- Views/Dashboard/Index.cshtml (mới)

## Logic
- Revenue: sum(UnitPrice * Quantity) đơn Delivered trong tháng hiện tại
- OrderCount: đếm distinct OrderId trong tháng
- ProductCount: đếm Product của seller (loại trừ tiêu đề bắt đầu "[ẨN]")
- AverageRating: average rating từ reviews của sản phẩm seller
- RecentOrders: 10 đơn gần nhất, project ra DTO tránh N+1

## Chú ý cho AI phiên sau
- Cache key: "dashboard_{sellerId}", sliding 60s (cấu hình trong appsettings.json DashboardCache:SlidingExpirationSeconds)
- Cần invalidate cache khi seller cập nhật đơn hàng (chưa implement)
