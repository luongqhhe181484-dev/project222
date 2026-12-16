# So sánh SellerHub vs eBay thật

> **Dự án:** PRN222 — SellerHub (eBay Clone)  
> **Ngày:** 2026-12-14  
> **Tác giả:** taido12358

---

## ✅ ĐÃ CÓ — Tương đương eBay

| Tính năng | SellerHub | eBay thật |
|---|---|---|
| **Dashboard tổng quan** | Doanh thu, đơn hàng, sản phẩm, điểm đánh giá | Seller Hub: Sales, Traffic, Listings, Messages |
| **Listing type** | BuyItNow / Auction / Best Offer | Fixed Price / Auction / Best Offer |
| **Hẹn giờ đăng** (Scheduled Listing) | PublishAt — ẩn trước giờ, tự hiện | eBay: schedule up to 3 weeks ahead |
| **Ẩn/hiện sản phẩm** | Toggle hide bằng prefix `[ẨN]` | End listing / relist |
| **Đấu giá** (Auction) | Start price, Reserve price, End time | Giống hệt |
| **Proxy Bidding** | Tự đặt max, hệ thống tự đấu | eBay tự động bidding đến max |
| **Shill Bidding prevention** | Chặn seller tự bid sản phẩm mình | eBay cấm, tự phát hiện |
| **Best Offer** | Submit → Accept/Decline/Counter, min%, auto-expire 48h | Giống hệt: Accept/Decline/Counter/Expire |
| **Escrow** | Tiền giữ Pending → Hold → Release sau 3 ngày | eBay Managed Payments: giữ tiền tới xác nhận giao |
| **Tồn kho** | Inventory tracking, auto-ẩn khi hết hàng | eBay: out-of-stock option, auto-end |
| **Voucher/Coupon** | Coupon module riêng | eBay Promotions Manager |
| **Đơn hàng** | Pending → Confirmed → Shipped → Delivered | Giống flow eBay |
| **Đánh giá** | Review module | eBay Feedback system |
| **Khiếu nại** | Dispute module | eBay Resolution Center |
| **Báo cáo** | Báo cáo doanh số | eBay Sales Report |

---

## ⚠️ CÓ NHƯNG CÒN ĐƠN GIẢN HƠN eBay

| Tính năng | SellerHub | eBay thật | Thiếu gì |
|---|---|---|---|
| **Phí listing** | Không tính phí | Insertion fee (miễn 250/tháng), Final Value Fee ~12-15% | Chưa trừ % hoa hồng tự động |
| **Đánh giá Seller** | Điểm 1-5 đơn giản | Positive/Neutral/Negative + tỷ lệ % + Top Rated Seller badge | Chưa có TRS status |
| **Báo cáo** | Doanh thu cơ bản | Traffic report, Listing quality score, Conversion rate | Chưa có phân tích lưu lượng |
| **Store tiers** | 1 loại shop | Basic/Premium/Anchor Store subscription | Chưa phân cấp shop |
| **Trả hàng/Hoàn tiền** | Khiếu nại chung | Returns Center đầy đủ, Return label tự động | Chưa có flow refund tự động |

---

## ❌ CHƯA CÓ — eBay thật có nhưng hệ thống chưa implement

| Tính năng | Mô tả trên eBay thật |
|---|---|
| **Product Variations** | 1 listing có nhiều biến thể (size S/M/L, màu xanh/đỏ), mỗi biến thể tồn kho riêng |
| **Promoted Listings** | Quảng cáo trả phí để listing hiện top, tính % trên doanh thu |
| **Second Chance Offer** | Sau đấu giá, offer cho người bid cao thứ 2 nếu winner không thanh toán |
| **Buy it Now giá giảm theo thời gian** | Markdown sale tự động (vd: sau 7 ngày giảm 10%) |
| **Shipping Integration** | In shipping label, tracking number, tích hợp USPS/UPS/FedEx |
| **Messages/Inbox** | Buyer-Seller nhắn tin trực tiếp trong nền tảng |
| **Bulk listing tools** | Upload nhiều sản phẩm cùng lúc bằng file CSV |
| **Watching/Watchlist** | Buyer theo dõi listing, seller thấy số người đang watch |
| **Item specifics / Catalog** | eBay có catalog chuẩn (Brand, MPN, EAN/UPC) buộc phải điền |
| **Global Shipping Program** | Tự động xử lý đơn quốc tế qua kho trung gian eBay |
| **Non-payment management** | Buyer không thanh toán → Unpaid Item → Relist tự động |

---

## Kết luận

**SellerHub đạt ~65-70% nghiệp vụ core của eBay.**

Các phần triển khai tốt nhất là **Auction + Proxy Bidding, Best Offer, Escrow** — đây chính xác là những gì eBay nổi bật và khác biệt so với các nền tảng thương mại điện tử thông thường.

Phần còn thiếu chủ yếu là **Product Variations, Messaging, Shipping integration, và Fee management** — những tính năng này cần thêm vài sprint nữa để hoàn thiện cho production.

---

*File được tạo tự động từ phân tích hệ thống — 14/12/2026*
