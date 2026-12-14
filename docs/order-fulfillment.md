# Đơn bán và vận chuyển giả lập

## Chạy và kiểm tra

Dùng SQL Server và .NET 9 như hướng dẫn chung. Khi khởi động, ứng dụng chạy tài nguyên `database/OrderFulfillment.sql` trên CSDL của chuỗi kết nối. Tập lệnh thêm cột còn thiếu và lịch sử xử lý, giữ lại vận đơn cũ. Có thể chạy trước trên đúng CSDL bằng tài khoản có quyền đổi lược đồ. Với CSDL cũ, vẫn dùng tập lệnh chung của nhóm để cập nhật các tính năng khác như đấu giá.

1. Mở hai phiên riêng, đăng nhập `nguyenseller` và `khachhang01` nếu dùng dữ liệu mẫu. Tại **Đơn hàng**, chọn đơn chờ xác nhận.
2. Xác nhận, in phiếu hai lần, đối chiếu mã vận đơn và địa chỉ. Đánh dấu đã đóng gói, bàn giao, đang giao rồi chọn kết quả. Ghi chú nội bộ chỉ hiện cho cửa hàng.
3. Ở trang mua sắm, chọn **Theo dõi đơn hàng** để xem cập nhật, đánh dấu đã đọc hoặc yêu cầu hủy trước khi bàn giao. Sau ba ngày chưa phản hồi, đơn đã thanh toán được giữ lại, đơn chưa thanh toán được hủy. Tác vụ chạy khi khởi động và sau mỗi năm phút.
4. Với sản phẩm `LocalPickup`, cửa hàng đánh dấu sẵn sàng. Người mua xem mã sáu số và đưa mã khi nhận hàng. Sau năm lần sai, người mua cần tải lại trang để lấy mã mới.
5. Sau khi giao, người mua có thể yêu cầu trả hàng theo chính sách. Cửa hàng duyệt và cấp mã RMA có địa chỉ nhận trả mặc định. Người mua in phiếu, xác nhận đã gửi. Cửa hàng chỉ xác nhận nhận lại khi hàng đã quay về.
6. Đăng nhập `seller2`, thử mở chi tiết và phiếu của một đơn chỉ có hàng của `nguyenseller`. Cả hai trả về HTTP 404.

Chạy `dotnet test SellerPlatform.sln -c Release` để kiểm tra các quy tắc xử lý.

## Giới hạn của mô phỏng

- Mỗi cặp đơn và cửa hàng có một kiện. Hủy hoặc trả hàng áp dụng cho cả kiện. Một kiện gồm nhiều sản phẩm giao tận nơi dùng phí cố định cao nhất nếu biết đủ phí. Mức tiết kiệm so với gửi rời chỉ là ước tính. Không sửa tiền đã thu hoặc gộp những lần thanh toán khác nhau.
- Các mặt hàng nhận trực tiếp và giao tận nơi của cùng shop cần được tách lúc đặt hàng. Đơn mẫu cũ thiếu bản ghi thanh toán vẫn xử lý được. Khi có bản ghi, cần xác nhận thanh toán hoặc chọn trả lúc nhận hàng.
- Ký quỹ dùng chung chỉ bắt đầu đếm ba ngày khi tất cả kiện giao thành công. Nếu kết quả giữa các shop khác nhau và có hủy hoặc trả, giao dịch chờ đối soát. Qua hạn giữ tiền, trang ví kiểm tra khiếu nại, trả hàng và điều kiện giải ngân. `RefundPending` là chờ hoàn tiền. Không có chuyển tiền thật.
- Số đơn hủy vì hết hàng được tính riêng cho từng cửa hàng. Việc xếp hạng tài khoản và xử phạt do hệ thống đánh giá quản lý.

## Nhận sự kiện vận chuyển

Đặt biến môi trường `Shipping__WebhookSecret` dài tối thiểu 32 ký tự cho ứng dụng và bộ giả lập. Nếu chưa thiết lập, đường dẫn trả về HTTP 404. Không lưu khóa vào Git.

Gửi `POST /api/shipping/events` với JSON gồm `trackingNumber` và `status`. Header `X-Shipping-Timestamp` là thời gian Unix theo giây, sai lệch tối đa 300 giây. Header `X-Shipping-Signature` là HMAC-SHA256 dạng hex của ba giá trị UTF-8 nối bằng một ký tự xuống dòng LF, lần lượt là timestamp, mã vận đơn và trạng thái. Không có LF cuối.

Sau khi shop bàn giao, bộ giả lập gửi lần lượt các trạng thái dưới đây. Sự kiện hợp lệ hoặc lặp lại trạng thái hiện tại trả về 204. Sai chữ ký trả về 401, không tìm thấy kiện trả về 404, chuyển sai bước trả về 409.

| Tuyến | Dữ liệu được gán trước khi xác nhận | Thứ tự cập nhật sau bàn giao |
| --- | --- | --- |
| Nội địa | Để trống `Route` | `Shipping`, sau đó `Delivered` hoặc `Failed` |
| Kho trung chuyển | `Route = International`, `LabelAddress` là địa chỉ kho nội địa | `AtHub`, `Shipping` sau khi thông quan, sau đó `Delivered` hoặc `Failed` |
| Kiểm định | `Route = Authentication`, `LabelAddress` là địa chỉ trung tâm | `Inspecting`, nếu đạt thì `Shipping` rồi `Delivered` hoặc `Failed`. Nếu không đạt thì `Rejected` và dừng giao |

Hai tuyến qua trung tâm cần dữ liệu do bước đặt hàng cung cấp trên `ShippingInfo` theo `orderId` và `sellerId`. Khi chạy thử có thể tạo trước bản ghi này trên CSDL thử nghiệm. Người bán không được tự duyệt kiểm định hoặc xác nhận thông quan. Chưa tích hợp hệ thống hải quan, thiết bị NFC hay hãng vận chuyển thật.

Ví dụ gửi một sự kiện từ Python 3 sau khi đặt biến môi trường, thay URL và mã vận đơn theo phiên chạy.

```python
import hashlib, hmac, json, os, time, urllib.request

url = "http://localhost:5000/api/shipping/events"
tracking, status = "SIM-000005-0001", "Shipping"
ts = str(int(time.time()))
key = os.environ["Shipping__WebhookSecret"].encode()
body = json.dumps({"trackingNumber": tracking, "status": status}).encode()
signature = hmac.new(key, f"{ts}\n{tracking}\n{status}".encode(), hashlib.sha256).hexdigest()
request = urllib.request.Request(url, data=body, headers={
    "Content-Type": "application/json",
    "X-Shipping-Timestamp": ts,
    "X-Shipping-Signature": signature
})
with urllib.request.urlopen(request) as response:
    print(response.status)
```
