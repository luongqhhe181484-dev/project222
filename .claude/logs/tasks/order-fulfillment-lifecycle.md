# Đơn bán theo cửa hàng và vận chuyển giả lập

Ngày 14/12/2026 · Nhánh `feature/order-fulfillment-lifecycle` · Đã triển khai và kiểm thử cục bộ

## Đã làm

- Tách đơn bán theo shop, ghi lịch sử và cấp một mã vận đơn cho mỗi kiện trong giao dịch SQL.
- Thêm xác nhận, đóng gói, bàn giao, in phiếu, nhận tại shop, hủy, trả hàng và thông báo trong ứng dụng.
- Đồng bộ trạng thái từng kiện với báo cáo và điều kiện ký quỹ. Tách cập nhật của trung tâm khỏi thao tác người bán.

## Tệp chính

- `Services/OrderFulfillment.cs`, `Services/OrderService.cs`, `Services/EscrowService.cs`, `Services/DashboardService.cs`
- `Controllers/OrderController.cs`, `Controllers/ShippingEventsController.cs`, `Controllers/HomeController.cs`
- `Views/Order/`, `Views/Home/OrderUpdates.cshtml`, `database/OrderFulfillment.sql`
- `Tests/OrderFulfillmentTests.cs` và `docs/order-fulfillment.md`

## Xác minh

Build và publish Release thành công. Tám ca xUnit đạt. Đã chạy thử SQL Server với lược đồ main, develop và cơ sở dữ liệu mới. Sáu yêu cầu xác nhận đồng thời cho cùng kiện chỉ tạo một mã và một dòng lịch sử. Đã kiểm tra cả trường hợp gửi sai chữ ký và người bán truy cập nhầm cửa hàng.

Commit có tiêu đề `feat(order): xử lý đơn bán và vận chuyển theo từng cửa hàng`.
