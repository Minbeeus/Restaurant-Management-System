# MA TRẬN MẪU DỮ LIỆU KIỂM THỬ (TEST DATA MATRIX)
## Hệ thống Restaurant Management System (Pizza Corner / Pizza Conner)
**Môi trường:** Production (`https://pizzacorner.cloud`)  
**Quy tắc an toàn:** Mọi dữ liệu phát sinh bắt buộc gắn tiền tố `[QA_TEST]` và dọn dẹp sạch sẽ sau kiểm thử.  

---

## 1. NHÓM 1: XÁC THỰC & PHÂN QUYỀN (AUTH & RBAC)

| Mã Dữ Liệu | Loại Dữ Liệu | Tham Số / Trường | Giá Trị Kiểm Thử | Mục Đích / Kỳ Vọng Xử Lý |
|---|---|---|---|---|
| **TD-AUTH-01** | Happy Path | `username` / `password` | `admin` / `Admin123!` | Đăng nhập Admin thành công, trả về JWT Token và Role `Admin`. |
| **TD-AUTH-02** | Happy Path | `pinCode` (Manager) | `026478` | Đăng nhập Quản lý ca thành công, trả về Role `Manager`, quyền POS & KDS. |
| **TD-AUTH-03** | Happy Path | `pinCode` (Cashier) | `002007` | Đăng nhập Thu ngân thành công, trả về Role `Cashier`, khu vực POS. |
| **TD-AUTH-04** | Happy Path | `pinCode` (Chef) | `147852` | Đăng nhập Đầu bếp thành công, trả về Role `Chef`, khu vực KDS. |
| **TD-AUTH-05** | Negative | `username` / `password` | `admin` / `WrongPass123` | Báo lỗi 401 Unauthorized (`LOGIN_FAILED`), không cấp token. |
| **TD-AUTH-06** | Negative | `pinCode` | `999999` (Mã PIN không tồn tại) | Báo lỗi 401 Unauthorized (`INVALID_PIN`), từ chối phiên. |
| **TD-AUTH-07** | Boundary | `username` / `password` | `""` (Rỗng) / `""` (Rỗng) | Báo lỗi Validation 400 Bad Request / Inline error cảnh báo bắt buộc nhập. |
| **TD-AUTH-08** | Boundary | `pinCode` | `""` (Rỗng), `" "` (Khoảng trắng) | Từ chối xác thực ngay tại frontend hoặc API, không crash server. |
| **TD-AUTH-09** | Boundary | `pinCode` | `"123"` (3 số), `"123456789"` (9 số) | Kiểm tra độ dài PIN (chuẩn 6 chữ số), từ chối định dạng sai. |
| **TD-AUTH-10** | Boundary | `pinCode` (Lockout) | `000000` x 5 lần liên tiếp | Kích hoạt khóa PIN tạm thời sau 5 lần nhập sai, trả về HTTP 429 (`PIN_LOCKED`). |
| **TD-AUTH-11** | Security | `username` (SQLi Probe) | `' OR '1'='1' --` | API từ chối với 401/400, không bị bypass xác thực. |
| **TD-AUTH-12** | Security | `username` (XSS Probe) | `<script>alert('XSS')</script>` | Hệ thống mã hóa đầu vào (HTML encode), không render script. |
| **TD-AUTH-13** | Security | `Authorization` Header | Bearer token bị làm giả / hết hạn | API trả về HTTP 401 Unauthorized. |
| **TD-AUTH-14** | Security | RBAC Crossing | Token của `Cashier` gọi API `GET /api/v1/auth/admin-only-test` | API trả về HTTP 403 Forbidden. |

---

## 2. NHÓM 2: QUẢN TRỊ HỆ THỐNG (ADMIN SITE - BOH)

| Mã Dữ Liệu | Loại Dữ Liệu | Trường / Đối Tượng | Giá Trị Kiểm Thử | Mục Đích / Kỳ Vọng Xử Lý |
|---|---|---|---|---|
| **TD-ADM-01** | Happy Path | Bàn mới (`POST /api/v1/tables`) | `{ name: "[QA_TEST] Bàn VIP 99", capacity: 4, areaId: 1002, sortOrder: 99 }` | Tạo bàn thành công, trả về HTTP 200/201, sinh `qrToken` tự động. |
| **TD-ADM-02** | Happy Path | Cập nhật vị trí bàn | `{ positionX: 450, positionY: 300, rotation: 0 }` | Lưu tọa độ kéo thả bàn trên sơ đồ mặt bằng, HTTP 200. |
| **TD-ADM-03** | Happy Path | Tạo Voucher mới | `{ code: "[QA_TEST]_GIAM30K", discountAmount: 30000, minOrderAmount: 150000, maxDiscountAmount: 30000, validUntil: "2026-12-31" }` | Tạo voucher thành công, áp dụng được cho đơn hợp lệ. |
| **TD-ADM-04** | Happy Path | Xuất báo cáo CSV | `fromDate = 2026-11-01`, `toDate = 2026-11-24` | Trả về file CSV có chứa UTF-8 BOM (`\uFEFF`), font tiếng Việt không lỗi. |
| **TD-ADM-05** | Negative | Bàn trùng tên | `{ name: "A01", areaId: 1002 }` (Trùng bàn đã có) | Trả về thông báo lỗi trùng lặp tên bàn trong cùng khu vực. |
| **TD-ADM-06** | Negative | Sức chứa âm | `{ name: "[QA_TEST] Bàn Lỗi", capacity: -5, areaId: 1002 }` | Trả về lỗi Validation 400 Bad Request (Sức chứa phải > 0). |
| **TD-ADM-07** | Boundary | Sức chứa biên | `capacity = 0`, `capacity = 1`, `capacity = 999` | Kiểm tra giới hạn sức chứa bàn (0 phải bị chặn, 1 và 999 được xử lý đúng). |
| **TD-ADM-08** | Boundary | Tên món ăn cực dài | Tên chuỗi > 255 ký tự: `"[QA_TEST] Pizza ... (260 ký tự)"` | Cắt gọn hoặc báo lỗi validation, không làm tràn giao diện bảng biểu. |
| **TD-ADM-09** | Boundary | Giá trị tiền cực lớn | `price = 999999999999` (999 tỷ VNĐ) | Kiểm tra chống tràn số (overflow), định dạng tiền tệ đúng format `đ`. |
| **TD-ADM-10** | Boundary | Voucher hết hạn | `validUntil = 2026-01-01` (Quá khứ) | Hệ thống từ chối áp dụng voucher khi khách hàng/thu ngân nhập mã. |
| **TD-ADM-11** | Boundary | Voucher chưa đủ điều kiện | Đơn 100.000đ áp dụng voucher yêu cầu tối thiểu 200.000đ | Báo lỗi không đủ điều kiện tối thiểu một cách thân thiện. |
| **TD-ADM-12** | Security | Tên bàn chứa XSS | `{ name: "[QA_TEST] <img src=x onerror=alert(1)>" }` | Ký tự HTML được escape an toàn khi hiển thị trên giao diện quản trị. |
| **TD-ADM-13** | Security | SQLi trong tìm kiếm | `SearchText = "' OR 1=1 --"` trong danh sách món/nhân viên | Trả về rỗng hoặc danh sách an toàn, không lộ lỗi SQL. |

---

## 3. NHÓM 3: BÁN HÀNG TẠI QUẦY (POS SITE)

| Mã Dữ Liệu | Loại Dữ Liệu | Chức Năng / Nghiệp Vụ | Dữ Liệu Đầu Vào | Kỳ Vọng Xử Lý |
|---|---|---|---|---|
| **TD-POS-01** | Happy Path | Tạo đơn tại bàn (Dine-in) | `tableId: 1002` (Bàn A01), Món: 1x Pizza Margherita (149k) | Đơn hàng tạo thành công, chuyển bàn A01 sang trạng thái Có khách (Occupied / status 1). |
| **TD-POS-02** | Happy Path | Tạo đơn mang về (Takeaway) | Khách: `[QA_TEST] Mang Về`, Món: 1x Mực Chiên Calamari (89k) | Tạo đơn mang về thành công, hiển thị trong danh sách chờ nhận. |
| **TD-POS-03** | Happy Path | Thanh toán tiền mặt chính xác | Đơn 149.000đ, `amountTendered = 149000` | Tiền thừa = 0đ, chuyển trạng thái đơn sang `Paid`, bàn tự động giải phóng (Available / status 0). |
| **TD-POS-04** | Happy Path | Thanh toán tiền mặt dư | Đơn 149.000đ, `amountTendered = 200000` | Tiền thừa = 51.000đ, tính toán chính xác, in hóa đơn chuẩn. |
| **TD-POS-05** | Happy Path | Tạo mã VietQR động | Đơn hàng ID hợp lệ, phương thức `VietQR` | Tạo payload VietQR chứa đúng số tài khoản, số tiền và nội dung chuyển khoản. |
| **TD-POS-06** | Happy Path | In xem trước K80 (Pre-bill) | Đơn hàng đang phục vụ | Hiển thị modal hóa đơn K80 không làm đơn hàng bị chuyển sang trạng thái Paid. |
| **TD-POS-07** | Negative | Tiền khách đưa thiếu | Đơn 149.000đ, `amountTendered = 100000` | Nút hoàn tất bị khóa hoặc API trả về lỗi không đủ tiền thanh toán. |
| **TD-POS-08** | Negative | Hủy món không có lý do | Yêu cầu hủy món đã chuyển bếp | Bắt buộc nhập lý do hủy món trước khi gửi phê duyệt. |
| **TD-POS-09** | Boundary | Số lượng món âm hoặc bằng 0 | `quantity = 0`, `quantity = -1` | Giỏ hàng tự động xóa món nếu số lượng giảm về 0; chặn số âm. |
| **TD-POS-10** | Boundary | Thanh toán đúp (Double-click) | Gửi 2 request thanh toán cùng 1 thời điểm | Khóa nút thanh toán sau lần bấm đầu tiên, chặn trừ tiền/tạo giao dịch lặp. |
| **TD-POS-11** | Security | IDOR đổi bàn trái phép | Chuyển đơn sang `tableId = 99999` không tồn tại | Trả về HTTP 404/400, không để đơn hàng bị mồ côi (orphaned). |

---

## 4. NHÓM 4: MÀN HÌNH BẾP (KDS)

| Mã Dữ Liệu | Loại Dữ Liệu | Thao Tác KDS | Dữ Liệu Đầu Vào | Kỳ Vọng Xử Lý |
|---|---|---|---|---|
| **TD-KDS-01** | Happy Path | Nhận đơn mới từ POS/QR | Sự kiện SignalR `NewOrderPlaced` | Vé order xuất hiện tức thì trên màn hình KDS không cần F5 trình duyệt. |
| **TD-KDS-02** | Happy Path | Chuyển trạng thái nấu | Bấm "Chế biến" cho món Pizza Margherita | Món chuyển sang màu vàng / trạng thái Cooking (`InPreparation`). |
| **TD-KDS-03** | Happy Path | Hoàn thành món | Bấm "Hoàn thành" cho tất cả các món trong vé | Vé đổi sang trạng thái Ready (Sẵn sàng phục vụ), kích hoạt SignalR báo POS. |
| **TD-KDS-04** | Happy Path | Đánh dấu Hết món (Sold Out) | Món ID `1073` (Bánh Bắp Nachos) | Bếp chuyển sang Hết hàng; POS và QR Ordering lập tức khóa nút chọn món đó. |
| **TD-KDS-05** | Negative | Hoàn thành vé đã hủy | Thao tác cập nhật trạng thái trên vé đã bị hủy tại POS | Báo lỗi hoặc tự động xóa vé khỏi màn hình KDS qua SignalR. |
| **TD-KDS-06** | Boundary | Đơn hàng có 50 món | Order với 50 món kèm ghi chú dài | Vé KDS tự động cuộn bên trong (scrollbar), không làm vỡ cột hiển thị. |
| **TD-KDS-07** | Security | Truy cập KDS không có quyền | Người dùng vai trò không có quyền KDS truy cập `/kds` | Điều hướng về trang đăng nhập hoặc Access Denied. |

---

## 5. NHÓM 5: KHÁCH HÀNG QUÉT MÃ QR (QR ORDERING)

| Mã Dữ Liệu | Loại Dữ Liệu | Thao Tác QR | Dữ Liệu Đầu Vào | Kỳ Vọng Xử Lý |
|---|---|---|---|---|
| **TD-QR-01** | Happy Path | Mở thực đơn hợp lệ | `tableId = 1002`, `token = QR_PIZZA_A01_8334d00bc36445c094673576aedaa575` | Tải thực đơn thành công, hiển thị đúng "Bàn A01 - Khu A". |
| **TD-QR-02** | Happy Path | Thêm món có Topping | Món Pizza + Topping: Thêm phô mai, Đế mỏng | Món trong giỏ có đủ thông tin tùy chọn và giá phụ thu được cộng đúng. |
| **TD-QR-03** | Happy Path | Nhập thông tin & Gửi đơn | Tên: `[QA_TEST] Khách Hàng`, SĐT: `0901234567` | Đơn hàng gửi thành công, chuyển hướng sang màn hình theo dõi đơn `/qr/status`. |
| **TD-QR-04** | Happy Path | Bỏ qua thông tin & Gửi đơn | Bấm "Bỏ qua tích điểm" (Gửi ẩn danh) | Đơn hàng gửi thành công, khách vẫn nhận diện được theo mã bàn. |
| **TD-QR-05** | Negative | Mã QR không có token | Truy cập `/qr` hoặc `/order` không có query params | Hiển thị thông báo thân thiện: "Mã QR không hợp lệ hoặc thiếu thông tin bàn." |
| **TD-QR-06** | Negative | Mã Token sai | `tableId = 1002`, `token = "TOKEN_GIA_MAO_123"` | Báo lỗi không hợp lệ, không tải dữ liệu món ăn. |
| **TD-QR-07** | Boundary | Giỏ hàng rỗng | Bấm "Gửi đơn" khi chưa chọn món nào | Nút giỏ hàng bị ẩn hoặc khóa, không cho phép gửi request rỗng lên server. |
| **TD-QR-08** | Boundary | Số điện thoại không hợp lệ | SĐT: `"12345"` (quá ngắn), `"abcde"` (chứa chữ) | Báo lỗi định dạng số điện thoại Việt Nam trước khi gửi. |
| **TD-QR-09** | Security | XSS trong ghi chú món ăn | Ghi chú: `<script>alert('hack')</script>` | Chuỗi được escape an toàn, không kích hoạt script trên POS hay KDS. |
| **TD-QR-10** | Security | SQLi trong tìm kiếm món | Từ khóa: `' OR '1'='1` | Không gây lỗi cú pháp cơ sở dữ liệu, hiển thị kết quả tìm kiếm an toàn. |

---

## 6. NHÓM 6: PHI CHỨC NĂNG (RESPONSIVE, API, BẢO MẬT)

| Mã Dữ Liệu | Loại Dữ Liệu | Khía Cạnh | Viewport / Kịch Bản Kiểm Thử | Kỳ Vọng Chuẩn |
|---|---|---|---|---|
| **TD-NFR-01** | UI/UX | Desktop 1920x1080 | Toàn bộ các trang Admin BOH, Dashboard, Báo cáo | Bố cục full màn hình, sidebar cố định, các widget chia cột cân đối. |
| **TD-NFR-02** | UI/UX | Laptop 1366x768 | Màn hình POS Thu ngân và Admin BOH | Không bị tràn màn hình ngang, bảng dữ liệu có scrollbar nội bộ khi dài. |
| **TD-NFR-03** | UI/UX | Tablet POS 1024x768 | Giao diện Bán hàng tại quầy (`/pos/dashboard`, `/pos/tables`) | Touch target các nút món ăn tối thiểu 44px, nút thanh toán nổi bật dễ bấm. |
| **TD-NFR-04** | UI/UX | Mobile QR 390x844 | Giao diện Khách hàng gọi món QR (`/order`) | Mobile-first chuẩn, thanh điều hướng dưới chân (bottom drawer) mượt mà. |
| **TD-NFR-05** | API | Performance | Tất cả các API `GET /api/v1/*` | Thời gian phản hồi < 500ms; cảnh báo nếu > 1500ms. |
| **TD-NFR-06** | API | Error Masking | Gọi API cố tình truyền dữ liệu sai cấu trúc JSON | Trả về 400 Bad Request chuẩn RFC 9110, tuyệt đối không lộ Exception Stack Trace. |
| **TD-NFR-07** | Security | Cookie Flags | Cookie `RestaurantAuth` và `.AspNetCore.Antiforgery` | Bắt buộc có cờ `HttpOnly`, `SameSite=Lax/Strict`, và `Secure` trên HTTPS. |
| **TD-NFR-08** | Security | Header Security | Headers phản hồi từ Nginx & Kestrel | Có `X-Frame-Options`, `Content-Security-Policy` hạn chế clickjacking. |
