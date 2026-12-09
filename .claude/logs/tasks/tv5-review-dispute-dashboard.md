# Task Log: TV5 - Đánh giá, Phản hồi, Khiếu nại & Báo cáo

- **Ngày thực hiện**: 2026-12-08
- **Phạm vi**:
  - Chuẩn hóa Schema DB (`CloneEbayDB.sql`, `Models/Review.cs`, `Models/Dispute.cs`, `Models/SystemFeedback.cs`, `CloneEbayDbContext.cs`) và `Services/DbSeeder.cs` (auto-migrate cột/bảng thiếu + seed dữ liệu mẫu cho `nguyenseller`, `seller2`, `khachhang01`).
  - Phân hệ Đánh giá & Phản hồi hệ thống (`ViewModels/ReviewViewModel.cs`, `Services/IReviewService.cs`, `Services/ReviewService.cs`, `Controllers/ReviewController.cs`, `Views/Review/Index.cshtml`, `Views/Review/SystemFeedback.cshtml`).
  - Hoàn thiện Khiếu nại (`Services/DisputeService.cs`, `ViewModels/DisputeViewModel.cs`, `Views/Dispute/Detail.cshtml`): tách biệt phản hồi Seller và kết quả xử lý từ Admin, chặn cập nhật khi đã Resolved.
  - Dashboard & Báo cáo (`ViewModels/DashboardViewModel.cs`, `Services/IDashboardService.cs`, `Services/DashboardService.cs`, `Controllers/DashboardController.cs`, `Views/Dashboard/Index.cshtml`, `Views/Dashboard/Reports.cshtml`): tính doanh thu theo `OrderTable.Status == "Delivered"`, cache stats bằng `IMemoryCache`, báo cáo theo tuần/tháng + Top sản phẩm.
  - Cập nhật `Program.cs` (DI), `Views/Shared/_Layout.cshtml` (Bootstrap 5.3 + Bootstrap Icons), `Views/Shared/_Header.cshtml` (tab Báo cáo).
- **Ghi chú**: `dotnet build --no-restore` báo thiếu `obj/project.assets.json` (cần `dotnet restore` trên môi trường có mạng).
