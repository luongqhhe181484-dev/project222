# SellerHub – JMeter Load Test

> **TV3 – Trung** | Issue: [#25](https://github.com/luongqhhe181484-dev/project222/issues/25)

## Yêu cầu

| Phần mềm | Phiên bản |
|----------|-----------|
| Apache JMeter | 5.6.3+ |
| Java | 11+ |
| SellerHub app | đang chạy local (`http://localhost:5000`) |

## Các kịch bản kiểm thử

| Mã | Tên kịch bản | Users | Vòng lặp | Mục tiêu |
|----|-------------|-------|---------|---------|
| TC01 | Đăng nhập Seller | 50 | 1 | Response time < 2s, success rate 100% |
| TC02 | Xem tồn kho | 100 | 3 | Response time < 1s, không lỗi 500 |
| TC03 | Tạo mã coupon | 20 | 1 | Không duplicate code, validate thời hạn |
| TC04 | Stress test toàn bộ dashboard | 200 | 5 | Server không crash, response < 3s |

## Cách chạy

### Bước 1 – Khởi động SellerHub
```bash
cd <project-root>
dotnet run --urls "http://localhost:5000"
```

### Bước 2 – Chạy JMeter GUI (kiểm tra kịch bản)
```bash
jmeter -t jmeter/SellerHub_LoadTest.jmx
```

### Bước 3 – Chạy JMeter headless (CI/CD)
```bash
mkdir -p jmeter/results
jmeter -n -t jmeter/SellerHub_LoadTest.jmx \
       -l jmeter/results/result.jtl \
       -e -o jmeter/results/html-report
```

### Bước 4 – Xem báo cáo HTML
```
Mở trình duyệt: jmeter/results/html-report/index.html
```

## Cấu hình tham số

Chỉnh sửa trong phần **User Defined Variables** của file `.jmx`:

| Biến | Mặc định | Mô tả |
|------|----------|-------|
| `HOST` | `localhost` | Server host |
| `PORT` | `5000` | Server port |
| `SELLER_EMAIL` | `seller@sellerhub.vn` | Email tài khoản test |
| `SELLER_PASSWORD` | `Password@123` | Mật khẩu tài khoản test |

## Ngưỡng chấp nhận (Acceptance Criteria)

```
- Tỉ lệ thành công (Success Rate) >= 99%
- Response time trung bình (Avg) < 1000ms
- Response time 90th percentile (P90) < 2000ms
- Không có lỗi HTTP 500
- Server không crash dưới tải 200 users đồng thời
```

## Kết quả mẫu (sau khi chạy)

Kết quả `.jtl` được lưu tại:
```
jmeter/results/TC01_login.jtl
jmeter/results/TC02_inventory.jtl
jmeter/results/TC03_coupon_create.jtl
jmeter/results/TC04_stress.jtl
```
