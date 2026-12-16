# Báo Cáo Thành Viên 2 — Đỗ Tiến Tài

> **MSSV:** HE181416  
> **GitHub:** taido12358  
> **Module:** Product Management  
> **Commits:** 44 commits  
> **Ngày cập nhật:** 2026-12-16

---

## 1. Tóm Tắt Đóng Góp

Phụ trách toàn bộ module **Quản Lý Sản Phẩm** — xương sống của nền tảng bán hàng. Ngoài các chức năng cơ bản (thêm/sửa/xóa sản phẩm), đã implement thêm 6 nghiệp vụ nâng cao mô phỏng theo cách hoạt động thực tế của sàn eBay.

---

## 2. Danh Sách Commits Quan Trọng

| Commit | Nội dung |
|--------|----------|
| `fb13f2c` | fix(TV2): sync Product.Title NVARCHAR(80) across Model + DB |
| `196ee08` | TV2: add validation summary NV1 Anti-Off-eBay |
| `0b6029c` | TV2+TV4 integration: wire RequireImmediatePayment → OrderFulfillment |
| `a841f5a` | feat(TV2): implement 5 remaining eBay business features |
| *(trước đó)* | Product CRUD, BestOffer, Auction, NV1–NV3 cơ bản |

---

## 3. Chi Tiết Nghiệp Vụ Đã Implement

### 3.1 CRUD Sản Phẩm (Thêm / Sửa / Ẩn / Xóa)

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Logic nghiệp vụ (kiểm tra, lưu DB) | `Services/ProductService.cs` |
> | Nhận request từ trình duyệt | `Controllers/ProductController.cs` |
> | Giao diện form tạo/sửa | `Views/Product/Create.cshtml`, `Views/Product/Edit.cshtml` |
> | Dữ liệu truyền vào form | `ViewModels/ProductViewModel.cs` |
> | Cấu trúc bảng trong DB | `Models/Product.cs` |

#### Tạo sản phẩm mới

Khi seller nhấn "Đăng sản phẩm", hệ thống sẽ kiểm tra nhiều điều kiện trước khi lưu:

- **Kiểm tra thông tin hợp lệ:** Tên, mô tả, giá, số lượng... đều phải điền đúng. Nếu thiếu hoặc sai định dạng thì hệ thống báo lỗi ngay, không cho lưu.
- **Upload ảnh có kiểm soát:** Chỉ nhận file ảnh thật (jpg, png, webp, gif). Mỗi ảnh không được vượt quá 5MB để tránh ảnh rác hoặc file nguy hiểm.
- **Tự động tạo tồn kho:** Khi sản phẩm được tạo, hệ thống tự mở một "kho hàng" tương ứng với số lượng seller nhập vào — seller không cần tạo thêm thủ công.
- **Tự đặt ngày hết hạn tin đăng:** Mỗi sản phẩm sau khi đăng sẽ tự hết hạn sau **30 ngày** (theo chuẩn "Good 'Til Canceled" của eBay). Sau 30 ngày, nếu còn hàng, hệ thống tự gia hạn thêm.
- **Chặn đấu giá lỗi logic:** Nếu seller đăng kiểu đấu giá (Auction) và đặt "Giá bảo lưu" (mức giá tối thiểu để bán) **thấp hơn hoặc bằng** giá khởi điểm → hệ thống chặn lại vì vô nghĩa.
- **Chặn BestOffer lỗi logic:** Nếu seller dùng tính năng "Chấp nhận/Từ chối đề nghị giá tự động" mà đặt ngưỡng chấp nhận **thấp hơn hoặc bằng** ngưỡng từ chối → hệ thống chặn vì ngược chiều.

#### Sửa sản phẩm

- **Không được sửa giá khi đấu giá đang diễn ra:** Nếu đã có người đặt giá (bidder) thì không cho thay đổi giá hay loại sản phẩm nữa — để đảm bảo công bằng cho người mua.
- **Vẫn được sửa các thông tin phụ:** Phí ship, chính sách đổi trả, ảnh, mô tả — những thứ không ảnh hưởng đến cuộc đấu giá.
- **Vẫn kiểm tra logic BestOffer** nếu seller cập nhật ngưỡng giá tự động.

#### Ẩn sản phẩm

Seller có thể ẩn sản phẩm để nó không hiện với người mua, nhưng:
- **Không được ẩn khi đấu giá đang có người đặt giá** — sẽ gây mất công bằng.
- Khi ẩn, tên sản phẩm sẽ được thêm prefix `[ẨN]` ở đầu để dễ nhận ra trong danh sách quản lý.

#### Xóa sản phẩm

Tương tự, **không được xóa sản phẩm đang có đấu giá** để bảo vệ người mua đã đặt giá.

---

### 3.2 Nghiệp Vụ eBay (6 tính năng nâng cao)

#### NV1 — Chống liên lạc ngoài sàn (Anti-Off-eBay Policy)

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Hàm quét nội dung (`CheckContentPolicy`) | `Services/ProductService.cs` — dòng ~510 |
> | Gọi kiểm tra khi tạo SP | `Services/ProductService.cs` → `CreateAsync()` |
> | Gọi kiểm tra khi sửa SP | `Services/ProductService.cs` → `UpdateAsync()` |
> | Hiển thị lỗi ra form | `Views/Product/Create.cshtml`, `Views/Product/Edit.cshtml` |

**Vấn đề:** Một số seller cố tình để lại số điện thoại, email, Zalo... trong tiêu đề hoặc mô tả sản phẩm để dẫn khách ra ngoài sàn giao dịch, bỏ qua hệ thống.

**Giải pháp:** Mỗi khi seller tạo hoặc sửa sản phẩm, hệ thống tự động quét nội dung để tìm:

| Loại thông tin bị chặn | Ví dụ |
|------------------------|-------|
| Số điện thoại Việt Nam | `0912345678`, `+84912345678` |
| Địa chỉ email | `abc@gmail.com` |
| Đường link website | `http://...`, `www....` |
| Tên mạng xã hội | `facebook`, `zalo`, `telegram`, `tiktok`... |
| Tên tài khoản mạng xã hội | `@username` |

Nếu tìm thấy bất kỳ thứ nào trong danh sách trên → báo lỗi rõ ràng, không cho đăng.

---

#### NV2 — Quảng cáo sản phẩm (Promoted Listings)

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Cột `adRate` trong DB | `Models/Product.cs` |
> | Validation `[Range(0, 20)]` | `ViewModels/ProductViewModel.cs` |
> | Thanh trượt % trên form | `Views/Product/Create.cshtml`, `Views/Product/Edit.cshtml` |
> | Badge "Promoted X%" trong danh sách | `Views/Product/Index.cshtml` |

**Vấn đề:** Seller muốn sản phẩm của mình được ưu tiên hiển thị hơn so với các seller khác.

**Giải pháp:** Seller có thể chọn "tỉ lệ quảng cáo" từ **0% đến 20%** (kéo thanh trượt). Đây là % phí quảng cáo thêm vào khi bán được hàng.

- Sản phẩm có quảng cáo sẽ hiển thị badge **"Promoted X%"** màu cam trong danh sách.
- Hệ thống chặn nếu nhập ngoài khoảng 0–20.

---

#### NV3 — Phương thức vận chuyển (Shipping)

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Cột `shippingType`, `shippingCost` trong DB | `Models/Product.cs` |
> | Validation bắt buộc chọn | `ViewModels/ProductViewModel.cs` |
> | Dropdown + ô nhập phí ship | `Views/Product/Create.cshtml`, `Views/Product/Edit.cshtml` |
> | JS ẩn/hiện ô phí ship | `Views/Product/Create.cshtml` (inline script cuối file) |

Seller phải chọn **một trong ba** cách giao hàng:

| Lựa chọn | Ý nghĩa |
|----------|---------|
| **Miễn phí ship** | Người mua không trả phí giao hàng |
| **Phí cố định** | Người mua trả thêm một mức phí ship do seller tự đặt |
| **Nhận tại chỗ** | Người mua tự đến lấy, không giao hàng |

- Nếu chọn "Phí cố định" thì ô nhập số tiền ship mới hiện ra.
- Bắt buộc phải chọn một trong ba — không được để trống.

---

#### NV4 — Yêu cầu thanh toán ngay (Immediate Payment)

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Cột `requireImmediatePayment` trong DB | `Models/Product.cs` |
> | Checkbox trên form | `Views/Product/Create.cshtml`, `Views/Product/Edit.cshtml` |
> | Truyền giá trị vào ViewModel | `ViewModels/ProductViewModel.cs` |
> | Xử lý khi tạo đơn hàng | `Services/OrderFulfillment.cs` (tích hợp TV4) |

**Vấn đề:** Một số người mua nhấn "Mua ngay" nhưng không thanh toán ngay → đơn hàng bị treo.

**Giải pháp:** Seller có thể bật/tắt tùy chọn **"Yêu cầu thanh toán ngay"** trên form sản phẩm (mặc định: **bật**).

- **Nếu bật:** Người mua nhấn mua → phải thanh toán ngay → đơn hàng được xác nhận tức thì.
- **Nếu tắt:** Người mua nhấn mua → đơn hàng ở trạng thái **"Chờ thanh toán"** cho đến khi họ trả tiền sau.

Tính năng này được tích hợp trực tiếp với module Đơn hàng (TV4) để xử lý tự động.

---

#### NV5 — Thời hạn tin đăng & Gia hạn tự động (Good 'Til Canceled)

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Cột `listingExpiresAt` trong DB | `Models/Product.cs` |
> | Đặt ngày hết hạn khi tạo SP | `Services/ProductService.cs` → `CreateAsync()` |
> | Hàm gia hạn tự động | `Services/ProductService.cs` → `AutoRenewGoodTilCanceledAsync()` |
> | Hàm Relist | `Services/ProductService.cs` → `RelistAsync()` |
> | Tab "Đã kết thúc" + nút Relist | `Views/Product/Index.cshtml` |
> | Gọi các hàm auto khi mở trang | `Controllers/ProductController.cs` → `Index()` |

**Vấn đề:** Tin đăng sản phẩm cần có ngày hết hạn, không tồn tại mãi mãi. eBay dùng chu kỳ **30 ngày**.

**Giải pháp đã implement:**

1. **Đặt ngày hết hạn tự động:** Mỗi sản phẩm khi tạo xong → tự gắn ngày hết hạn = ngày tạo + 30 ngày.

2. **Gia hạn tự động:** Mỗi khi seller mở trang danh sách sản phẩm, hệ thống ngầm kiểm tra:
   - Nếu sản phẩm còn **≤ 2 ngày** là hết hạn **VÀ** còn hàng → tự động gia hạn thêm 30 ngày mà không cần seller làm gì.
   - Nếu hết hàng thì không gia hạn, để tin tự hết.

3. **Tab "Đã kết thúc":** Seller có thể xem lại các sản phẩm đã hết hạn trong một tab riêng.

4. **Đăng lại (Relist):** Với sản phẩm đã hết hạn, seller có thể nhấn **"Đăng lại"** — hệ thống tự sao chép thông tin cũ và tạo tin đăng mới với ngày hết hạn 30 ngày tiếp theo.

---

#### NV6 — Hiển thị số lượng đã bán (QuantitySold)

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Truy vấn tổng số bán từ đơn hàng | `Services/ProductService.cs` → `GetListAsync()` |
> | Trường `QuantitySold` trong ViewModel | `ViewModels/ProductViewModel.cs` |
> | Hiển thị "X đã bán" | `Views/Product/Index.cshtml` |

**Vấn đề:** Người mua muốn biết sản phẩm có được ưa chuộng không.

**Giải pháp:** Hệ thống đếm tổng số lượng đã bán của mỗi sản phẩm bằng cách tổng hợp dữ liệu từ bảng đơn hàng. Kết quả hiển thị ngay dưới tên sản phẩm: **"X đã bán"**.

> *Ví dụ: "Áo thun basic — 47 đã bán"*

---

### 3.3 BestOffer — Cho phép thương lượng giá

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Logic tự động accept/decline | `Services/BestOfferService.cs` → `ProcessAutoDecisionAsync()` |
> | Giao diện seller duyệt thủ công | `Views/BestOffer/Index.cshtml` |
> | Nhận request accept/decline từ seller | `Controllers/BestOfferController.cs` |
> | Cấu trúc bảng BestOffer trong DB | `Models/BestOffer.cs` |
> | Cột `autoAcceptPercent`, `minOfferPercent` | `Models/Product.cs` |

**Mô tả nghiệp vụ:** Thay vì giá cố định, seller có thể cho phép người mua **đề xuất giá** của họ. Seller có thể xử lý thủ công hoặc để hệ thống tự quyết định:

- **Tự động chấp nhận:** Nếu giá người mua đề xuất **≥ X% giá bán** (do seller đặt) → hệ thống tự accept ngay.
- **Tự động từ chối:** Nếu giá đề xuất **< Y% giá bán** (do seller đặt) → hệ thống tự reject ngay.
- **Vùng xám ở giữa:** Nếu giá nằm giữa Y và X → chờ seller xem xét thủ công tại trang "Quản lý đề nghị giá".

> *Ví dụ: Sản phẩm 1.000.000₫. Seller đặt auto-accept = 90%, auto-decline = 70%.*
> - Khách đề xuất 950.000₫ (95%) → Tự động ACCEPT.
> - Khách đề xuất 650.000₫ (65%) → Tự động REJECT.
> - Khách đề xuất 800.000₫ (80%) → Chờ seller duyệt tay.

---

### 3.4 Auction — Đấu giá

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Logic đặt giá (Proxy Bidding, chặn Shill) | `Services/AuctionService.cs` → `PlaceBidAsync()` |
> | Nhận request đặt giá từ người mua | `Controllers/AuctionController.cs` |
> | Cấu trúc bảng Bid trong DB | `Models/Bid.cs` |
> | Giao diện trang đấu giá | `Views/Auction/` |

**Mô tả nghiệp vụ:** Người mua cạnh tranh nhau đặt giá. Ai trả cao nhất khi hết thời gian thì mua được.

**Các tính năng bảo vệ đã implement:**

| Tính năng | Giải thích |
|-----------|-----------|
| **Proxy Bidding** | Người mua chỉ cần nhập mức giá tối đa họ muốn trả. Hệ thống tự đặt giá tăng dần thay mặt họ, không để lộ mức tối đa, cho đến khi thắng hoặc vượt quá giới hạn. |
| **Chặn Shill Bidding** | Seller **không được** đặt giá cho chính sản phẩm của mình để "thổi giá" ảo. Hệ thống kiểm tra và chặn ngay. |
| **Bid Increment tối thiểu** | Mỗi lần đặt giá phải tăng thêm một mức tối thiểu (không phải chỉ 1₫) để cuộc đấu giá có ý nghĩa. |
| **Thời gian linh hoạt** | Seller chọn kéo dài bao lâu: 1 / 3 / 5 / 7 / 10 ngày. |

---

### 3.5 Rate Limiting — Chống spam tạo sản phẩm

> **Code nằm ở đâu:**
> | Vai trò | File |
> |---------|------|
> | Cấu hình policy giới hạn (5 lần/phút) | `Program.cs` |
> | Gắn policy vào action tạo sản phẩm | `Controllers/ProductController.cs` → `Create()` |

**Vấn đề:** Bot hoặc người dùng xấu có thể tạo hàng trăm sản phẩm trong vài giây để làm rác hệ thống.

**Giải pháp:** Mỗi seller chỉ được tạo tối đa **5 sản phẩm trong 1 phút**. Nếu vượt quá → hệ thống tự động chặn và trả về lỗi, không cần can thiệp thủ công.

---

## 4. Vấn Đề Kỹ Thuật Đáng Chú Ý

### Xử lý nhiều người dùng cùng lúc (Thread Safety)

Khi nhiều seller dùng hệ thống cùng một lúc và cùng ghi log vào một file, có thể xảy ra xung đột dữ liệu. Giải pháp: dùng "khóa" (SemaphoreSlim) để đảm bảo chỉ một request được ghi vào file tại một thời điểm, các request khác xếp hàng chờ.

### Kết nối database an toàn

Thay vì dùng chung một kết nối database cho tất cả mọi thứ (dễ gây lỗi khi nhiều tác vụ chạy song song), mỗi thao tác quan trọng mở kết nối riêng, dùng xong thì đóng. Đây là cách tiếp cận an toàn hơn khi hệ thống có nhiều người dùng.

### Tự động hóa khi mở trang danh sách

Mỗi lần seller truy cập trang "Sản phẩm của tôi", hệ thống ngầm chạy 3 việc tự động:

1. **Đăng sản phẩm đã lên lịch** — Những SP seller đã đặt giờ đăng trước đó sẽ tự công khai.
2. **Ẩn sản phẩm hết hàng** — SP nào tồn kho về 0 sẽ tự động ẩn, không cần seller làm thủ công.
3. **Gia hạn tin sắp hết hạn** — SP còn ≤ 2 ngày là hết hạn và còn hàng sẽ tự gia hạn thêm 30 ngày.

---

## 5. Bug Đã Fix

| Bug | Vấn đề | Cách fix |
|-----|--------|----------|
| Lỗi độ dài tiêu đề sản phẩm | Code quy định tiêu đề tối đa 255 ký tự, nhưng form chỉ cho nhập 80 ký tự — không đồng bộ dẫn đến lỗi. | Đổi lại cả code lẫn cơ sở dữ liệu về đúng 80 ký tự như eBay quy định. |

---

## 6. Hướng Phát Triển Tiếp Theo

- [ ] Hỗ trợ nhiều loại tiền tệ (USD / VND)
- [ ] AI gợi ý giá dựa trên lịch sử bán hàng
- [ ] Đăng nhiều sản phẩm cùng lúc từ file CSV
- [ ] Cập nhật đấu giá theo thời gian thực (không cần F5 trang)

---

*⚠️ File này không commit lên Git — chỉ dùng nội bộ nhóm.*
