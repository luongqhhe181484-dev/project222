# Xử lý đơn bán và vận chuyển

Ngày 04/12/2026 · Nhánh `feature/order-fulfillment` · Nhánh gốc `develop` tại `97d269d`.

## Chạy thử trên Visual Studio

Mở `SellerPlatform.sln` với .NET 9 SDK, chọn cấu hình chạy **Order Demo** rồi nhấn **F5**. Cấu hình này dùng Windows Authentication trên instance `.\SQLEXPRESS` và tự khởi tạo database `CloneEbayDB_OrderDemo`. Nếu SQL Server trên máy dùng instance khác, sửa phần `Server` của cấu hình **Order Demo** trong `Properties/launchSettings.json`.

| Tài khoản | Mật khẩu thử | Dữ liệu ban đầu |
| --- | --- | --- |
| `nguyenseller` | `Password@123` | Hai đơn chờ xác nhận |
| `sellerhanoi` | `Password@123` | Một đơn của cửa hàng thứ hai |
| `khachhang01` | `Password@123` | Người mua của ba đơn mẫu |

1. Đăng nhập `nguyenseller`, chọn **Kênh người bán → Vào SellerHub → Đơn hàng** và mở một mã đơn.
2. Nhấn **Xác nhận đơn hàng**. Mở **In phiếu vận chuyển**, in thử rồi quay lại mở phiếu lần nữa để đối chiếu mã.
3. Chọn **Bắt đầu giao hàng**, nhập ghi chú nếu cần, chọn **Giao thành công** hoặc **Giao thất bại** và lưu. Dùng đơn thứ hai để thử kết quả còn lại.
4. Đăng nhập `sellerhanoi` để thử quyền với đường dẫn đơn và phiếu của cửa hàng đầu tiên. Đăng nhập `khachhang01` và chọn **Theo dõi đơn hàng** để xem các lần cập nhật.

## Dữ liệu và hành vi

- `database/OrderFulfillment.sql` cập nhật bảng vận chuyển và tạo bảng lịch sử trên database hiện dùng. `database/SampleOrders.sql` thêm địa chỉ, sản phẩm và ba đơn mẫu. Có thể chạy lại hai script sau khi đã xử lý đơn.
- Mỗi cửa hàng có một vận đơn cho phần hàng của mình. Xác nhận, chuyển trạng thái và ghi lịch sử dùng chung một giao dịch SQL. Trang in đọc mã đã lưu trong `ShippingInfo`.
- Mỗi dòng trong `OrderStatusHistory` lưu cửa hàng, đơn, trạng thái cũ và mới, thời gian và ghi chú nội bộ. Người mua thấy thời điểm và trạng thái qua mục theo dõi đơn.
- Đơn cũ của một cửa hàng tiếp tục dùng mã vận đơn hiện có. Đơn đã xác nhận còn thiếu mã có thao tác **Tạo phiếu vận chuyển**. Với đơn nhiều cửa hàng, danh sách, phiếu, thống kê và kết quả giao phản ánh phần hàng của từng cửa hàng.

## Kiểm tra

Đã build Release bằng .NET 9 SDK, kiểm tra luồng MVC với SQL Server 2022 trên database mới và database theo script gốc. Các ca kiểm tra gồm xác nhận đồng thời, in lại phiếu, hai kết quả giao, quyền theo cửa hàng, đơn nhiều cửa hàng, ghi chú nội bộ, dữ liệu mẫu chạy lặp và phiếu cũ. Đã thao tác qua Chromium và xuất phiếu A4 một trang.

Thay đổi khởi động nằm trong commit `38d6453`. Phần đơn bán nằm trong commit `5345ea7`.
