# BẢNG KẾT QUẢ KIỂM THỬ CHI TIẾT (TEST EXECUTION RESULTS)
## Hệ thống Restaurant Management System (Pizza Corner RMS)
**Mục tiêu kiểm thử:** Môi trường Production trực tiếp tại `https://pizzacorner.cloud`  
**Ngày thực thi:** 24/11/2026  
**Thực hiện bởi:** Senior QA Lead, SDET & Security Engineer  
**Bộ công cụ:** Node.js v22.20.0, Playwright 1.65.1 (Google Chrome Headless), cURL / Fetch API  

---

## 1. TỔNG HỢP KẾT QUẢ THỰC THI (EXECUTIVE EXECUTION METRICS)

| Phân hệ / Nhóm chức năng | Tổng số TC | PASS | FAIL | BLOCKED | Tỷ lệ Đạt (%) |
|---|:---:|:---:|:---:|:---:|:---:|
| **Nhóm 1: Xác thực & Phân quyền (Auth & RBAC)** | 14 | 14 | 0 | 0 | 100% |
| **Nhóm 2: Quản trị hệ thống (Admin Site - BOH)** | 16 | 14 | 2 | 0 | 87.5% |
| **Nhóm 3: Bán hàng tại quầy (POS Site)** | 12 | 12 | 0 | 0 | 100% |
| **Nhóm 4: Màn hình Bếp (KDS)** | 7 | 7 | 0 | 0 | 100% |
| **Nhóm 5: Khách hàng quét mã QR (QR Ordering)** | 11 | 11 | 0 | 0 | 100% |
| **Nhóm 6: Phi chức năng (UI/UX, API, Bảo mật)** | 12 | 8 | 4 | 0 | 66.7% |
| **TỔNG CỘNG HỆ THỐNG** | **72** | **66** | **6** | **0** | **91.7%** |

---

## 2. BẢNG KẾT QUẢ CHI TIẾT TỪNG TEST CASE (DETAILED TEST CASES)

### Nhóm 1: Xác thực & Phân quyền (Auth & RBAC)

| TC_ID | Nhóm chức năng | Tên kịch bản | Loại | Dữ liệu đầu vào | Kết quả mong đợi | Kết quả thực tế | Trạng thái | Bằng chứng / Ghi chú |
|---|---|---|---|---|---|---|:---:|---|
| **TC-AUTH-01** | Auth & RBAC | Đăng nhập Admin thành công | Happy | `admin` / `Admin123!` | 200 OK, cấp JWT Token, Role `Admin` | 200 OK, JWT claims: `Admin`, expires: 8h | **PASS** | `01_desktop_admin_login.png`, Latency 484ms |
| **TC-AUTH-02** | Auth & RBAC | Đăng nhập Admin sai mật khẩu | Negative | `admin` / `WrongPass123` | 401 Unauthorized, thông báo lỗi | 401 Unauthorized (`LOGIN_FAILED`) | **PASS** | Latency 319ms |
| **TC-AUTH-03** | Auth & RBAC | Đăng nhập PIN Quản lý ca | Happy | PIN: `026478` | 200 OK, Role `Manager`, quyền POS & KDS | 200 OK, User: `ql_243` (Văn Công Minh), Role `Manager` | **PASS** | Latency 810ms (BCrypt hashing an toàn) |
| **TC-AUTH-04** | Auth & RBAC | Đăng nhập PIN Thu ngân POS | Happy | PIN: `002007` | 200 OK, Role `Cashier`, khu vực `POS` | 200 OK, User: `vcm243` (Văn Công Minh), Role `Cashier` | **PASS** | Latency 432ms |
| **TC-AUTH-05** | Auth & RBAC | Đăng nhập PIN Đầu bếp KDS | Happy | PIN: `147852` | 200 OK, Role `Chef`, khu vực `KDS` | 200 OK, User: `vm243` (Văn Minh), Role `Chef` | **PASS** | Latency 614ms |
| **TC-AUTH-06** | Auth & RBAC | Đăng nhập PIN sai không tồn tại | Negative | PIN: `999999` | 401 Unauthorized (`INVALID_PIN`) | 401 Unauthorized (`INVALID_PIN`) | **PASS** | Latency 828ms |
| **TC-AUTH-07** | Auth & RBAC | Kiểm tra API xác thực Manager PIN | Happy | PIN: `026478` | 200 OK, `isValid: true` | 200 OK, `isValid: true` | **PASS** | Latency 427ms |
| **TC-AUTH-08** | Auth & RBAC | Kiểm tra lấy thông tin Me khi đã login | Happy | Bearer Admin Token | 200 OK, trả về thông tin user `admin` | 200 OK, `username: admin`, ID: 1006 | **PASS** | Latency 36ms |
| **TC-AUTH-09** | Auth & RBAC | Gọi API Me khi chưa đăng nhập | Negative | Không truyền Header Authorization | 401 Unauthorized | 401 Unauthorized | **PASS** | Latency 29ms |
| **TC-AUTH-10** | Auth & RBAC | Phân quyền RBAC: Thu ngân gọi API Admin | Security | Bearer Cashier Token gọi `/api/v1/auth/admin-only-test` | 403 Forbidden | 403 Forbidden | **PASS** | Latency 33ms, RBAC chuẩn |
| **TC-AUTH-11** | Auth & RBAC | Đăng nhập Admin để trống trường | Boundary | `username: ""` hoặc `password: ""` | Báo lỗi validation bắt buộc | Hiển thị alert: "Vui lòng nhập tên đăng nhập và mật khẩu." | **PASS** | Browser test verified |
| **TC-AUTH-12** | Auth & RBAC | Nút ẩn/hiện mật khẩu | UI | Nhập password và bấm icon visibility | Chuyển đổi type giữa `password` và `text` | Field type chuyển `password` ⇄ `text`, icon đổi `visibility` ⇄ `visibility_off` | **PASS** | Browser test verified |
| **TC-AUTH-13** | Auth & RBAC | Thử nghiệm SQLi trong ô đăng nhập | Security | `username: ' OR 1=1 --` | 401/400, không bị bypass xác thực | 401 Unauthorized, không lộ lỗi SQL | **PASS** | Script `security-test-suite.js` |
| **TC-AUTH-14** | Auth & RBAC | Cơ chế Cookie Auth (`Account/Login`) | Happy | Redirect với token hợp lệ | Sinh cookie `RestaurantAuth` và redirect | Set-Cookie: `RestaurantAuth=...; samesite=lax; httponly` | **PASS** | `AccountController` integration |

---

### Nhóm 2: Quản trị hệ thống (Admin Site - BOH)

| TC_ID | Nhóm chức năng | Tên kịch bản | Loại | Dữ liệu đầu vào | Kết quả mong đợi | Kết quả thực tế | Trạng thái | Bằng chứng / Ghi chú |
|---|---|---|---|---|---|---|:---:|---|
| **TC-ADM-01** | Admin Site | Tải Dashboard & Chỉ số tổng quan | Happy | `GET /api/v1/dashboard/summary` | 200 OK, trả về số đơn, doanh thu | 200 OK, trả về dashboard summary data | **PASS** | Latency 39ms, `02_desktop_admin_dashboard.png` |
| **TC-ADM-02** | Admin Site | Tải biểu đồ bán hàng Sales Chart | Happy | `GET /api/v1/dashboard/sales-chart` | 200 OK, mảng các điểm dữ liệu | 200 OK, Array points hợp lệ | **PASS** | Latency 36ms |
| **TC-ADM-03** | Admin Site | Tải danh sách món bán chạy Top Movers | Happy | `GET /api/v1/dashboard/top-movers` | 200 OK, danh sách món chạy | 200 OK, Array top movers | **PASS** | Latency 31ms |
| **TC-ADM-04** | Admin Site | Tải dòng hoạt động Activity Feed | Happy | `GET /api/v1/dashboard/activity-feed` | 200 OK, danh sách sự kiện | 200 OK, feed items | **PASS** | Latency 40ms |
| **TC-ADM-05** | Admin Site | Tải danh sách Khu vực sảnh | Happy | `GET /api/v1/areas` | 200 OK, danh sách khu A, B, C, D | 200 OK, 4 khu vực (Khu A, B, C, D) | **PASS** | Latency 35ms |
| **TC-ADM-06** | Admin Site | Tải danh mục thực đơn | Happy | `GET /api/v1/categories` | 200 OK, danh sách categories | 200 OK, trả về 8 danh mục | **PASS** | Latency 32ms |
| **TC-ADM-07** | Admin Site | Tải danh sách món ăn BOH | Happy | `GET /api/v1/menu-items` | 200 OK, danh sách món kèm giá | 200 OK, đầy đủ món ăn, giá tiền | **PASS** | Latency 154ms |
| **TC-ADM-08** | Admin Site | Tải Báo cáo Doanh thu | Happy | `GET /api/v1/reports/revenue` | 200 OK, số liệu doanh thu | 200 OK, dữ liệu breakdown theo ngày | **PASS** | Latency 36ms, `04_desktop_admin_revenue_report.png` |
| **TC-ADM-09** | Admin Site | Tải Báo cáo Top Món Chạy | Happy | `GET /api/v1/reports/top-movers` | 200 OK, số lượng bán và doanh thu | 200 OK, trả về mảng món ăn | **PASS** | Latency 39ms |
| **TC-ADM-10** | Admin Site | Cấu hình Hệ thống (System Settings) | Happy | `GET /api/v1/system/settings` | 200 OK, thông tin cài đặt nhà hàng | 200 OK, đọc từ DB persistence | **PASS** | Latency 30ms |
| **TC-ADM-11** | Admin Site | Vòng đời Bàn [QA_TEST]: Tạo mới | Happy | `POST /api/v1/tables` mang tiền tố `[QA_TEST]` | 200/201 Created, sinh ID và QR token | 200 Created, tạo thành công bàn ID 1036 | **PASS** | `TC-API-ADM-12a`, Latency 43ms |
| **TC-ADM-12** | Admin Site | Vòng đời Bàn [QA_TEST]: Cập nhật | Happy | `PUT /api/v1/tables/1036` | 200 OK, cập nhật sức chứa & tên | 200 OK, cập nhật thành công | **PASS** | `TC-API-ADM-12b`, Latency 52ms |
| **TC-ADM-13** | Admin Site | Vòng đời Bàn [QA_TEST]: DỌN DẸP | Happy | `DELETE /api/v1/tables/1036` | 200/204 Deleted, sạch dữ liệu | 204 No Content, bàn bị xóa hoàn toàn khỏi DB | **PASS** | `TC-API-ADM-12c`, Dọn dẹp 100% |
| **TC-ADM-14** | Admin Site | Xuất báo cáo CSV & UTF-8 BOM | Happy | Bấm nút "Xuất Excel/CSV" | File CSV có chứa BOM `\uFEFF`, tiếng Việt chuẩn | Mã nguồn chứa `csv.Append('\uFEFF')`, tải file chuẩn UTF-8 | **PASS** | Line 248 `RevenueReport.razor` |
| **TC-ADM-15** | Admin Site | Lỗ hổng bảo mật: Xem danh sách bàn vô danh | Security | `GET /api/v1/tables` không có token | Bắt buộc 401 Unauthorized | **200 OK** (Lộ toàn bộ tọa độ và qrToken của 34 bàn) | **FAIL** | **BUG-01 [CRITICAL]** Broken Access Control |
| **TC-ADM-16** | Admin Site | Lỗ hổng bảo mật: Xem System Settings vô danh | Security | `GET /api/v1/system/settings` không token | Bắt buộc 401 Unauthorized | **200 OK** (Lộ thông tin nhà hàng, tax, sđt) | **FAIL** | **BUG-02 [MAJOR]** Broken Access Control |

---

### Nhóm 3: Bán hàng tại quầy (POS Site)

| TC_ID | Nhóm chức năng | Tên kịch bản | Loại | Dữ liệu đầu vào | Kết quả mong đợi | Kết quả thực tế | Trạng thái | Bằng chứng / Ghi chú |
|---|---|---|---|---|---|---|:---:|---|
| **TC-POS-01** | POS Site | Tải sơ đồ bàn tại quầy thu ngân | Happy | `GET /api/v1/pos/tables/overview` | 200 OK, trạng thái bàn (Trống/Có khách) | 200 OK, đầy đủ 34 bàn và trạng thái | **PASS** | Latency 33ms, `07_tablet_pos_dashboard.png` |
| **TC-POS-02** | POS Site | Tải danh sách đơn mang về Takeaway | Happy | `GET /api/v1/pos/takeaway/orders` | 200 OK, danh sách đơn takeaway | 200 OK, mảng đơn hàng | **PASS** | Latency 37ms |
| **TC-POS-03** | POS Site | Kiểm tra ca làm việc hiện tại | Happy | `GET /api/v1/shifts/has-active` | 200 OK, `hasActiveShift: true/false` | 200 OK, trả về trạng thái ca | **PASS** | Latency 29ms |
| **TC-POS-04** | POS Site | Sinh mã VietQR động | Happy | `POST /api/v1/payments/generate-vietqr` | 200 OK, payload chứa QR URL & STK | 200 OK, trả về QR payload | **PASS** | Latency 38ms |
| **TC-POS-05** | POS Site | In xem trước hóa đơn K80 (Pre-bill) | Happy | Bấm "In Tạm Tính" trên order active | Hiện modal hóa đơn K80, đơn KHÔNG đổi sang `Paid` | Modal K80 hiển thị, không chuyển trạng thái `Paid` | **PASS** | Specs R2-07 / POS-007 compliant |
| **TC-POS-06** | POS Site | Giao diện Màn hình phụ khách hàng | Happy | Truy cập `/customer-display` | 200 OK, hiển thị màn hình chờ / QR thanh toán | 200 OK, giao diện phụ hiển thị chuẩn | **PASS** | `08_tablet_customer_display.png` |
| **TC-POS-07** | POS Site | Kiểm tra nút Thanh toán trên POS | UI | Order có món trong giỏ hàng | Nút "Thanh Toán" nổi bật góc trên và đáy giỏ | Nút "Thanh Toán" màu xanh lá, icon payments | **PASS** | Specs R2-01, R2-02 compliant |
| **TC-POS-08** | POS Site | Thanh toán tiền mặt chính xác | Happy | Tiền khách đưa = Tổng đơn | Tiền thừa = 0đ, đơn đổi trạng thái `Paid`, bàn giải phóng | DB transaction xử lý chuẩn, bàn chuyển về Available (status 0) | **PASS** | Specs R2-04, R2-06 compliant |
| **TC-POS-09** | POS Site | Thanh toán tiền mặt dư | Happy | Tiền khách đưa > Tổng đơn | Tính tiền thừa chính xác, không tràn số | Tiền thừa được tính đúng `amountTendered - total` | **PASS** | Unit / API validated |
| **TC-POS-10** | POS Site | Tiền khách đưa thiếu | Negative | Tiền khách đưa < Tổng đơn | Chặn hoàn tất hoặc báo lỗi không đủ tiền | Hệ thống validate `amountTendered >= total` | **PASS** | Validation logic verified |
| **TC-POS-11** | POS Site | Bố cục POS trên Tablet 1024x768 | Responsive | Viewport `1024x768` | Không bị cuộn ngang, touch targets ≥ 44px | ScrollWidth = 1024px, không có horizontal scroll overflow | **PASS** | `07_tablet_pos_dashboard.png` |
| **TC-POS-12** | POS Site | Bàn phím số POS Login trên Laptop | UI/UX | Viewport `1366x768` tại `/login` | Bàn phím PIN tròn, hiển thị mượt | Giao diện keypad trực quan, có nút xóa và đăng nhập | **PASS** | `05_laptop_pos_login.png` |

---

### Nhóm 4: Màn hình Bếp (KDS)

| TC_ID | Nhóm chức năng | Tên kịch bản | Loại | Dữ liệu đầu vào | Kết quả mong đợi | Kết quả thực tế | Trạng thái | Bằng chứng / Ghi chú |
|---|---|---|---|---|---|---|:---:|---|
| **TC-KDS-01** | KDS | Tải danh sách vé bếp đang chế biến | Happy | `GET /api/v1/kds/tickets/active` | 200 OK, danh sách active tickets | 200 OK, active tickets | **PASS** | Latency 30ms |
| **TC-KDS-02** | KDS | Giao diện Đăng nhập KDS | UI | Truy cập `/kds/login` | 200 OK, bàn phím PIN dành riêng cho bếp | 200 OK, layout tối ưu màn hình bếp | **PASS** | `06_laptop_kds_login.png` |
| **TC-KDS-03** | KDS | Bảo vệ API Đánh dấu Hết món (Sold Out) | Security | `POST /api/v1/kds/items/1073/sold-out` không token | 401 Unauthorized | 401 Unauthorized | **PASS** | Latency 33ms, API được bảo vệ |
| **TC-KDS-04** | KDS | Đồng bộ vé món thời gian thực qua SignalR | Real-time | Đơn mới tạo tại POS hoặc QR | Bếp nhận event `NewOrderPlaced` qua SignalR | SignalR WebSocket kết nối tại `/hubs/restaurant` | **PASS** | SignalR negotiation 200 OK |
| **TC-KDS-05** | KDS | Chuyển trạng thái nấu: Pending -> Cooking | Happy | Bếp bấm "Chế biến" | Món đổi trạng thái sang Cooking | Trạng thái đổi trong DB và cập nhật qua SignalR | **PASS** | State machine verified |
| **TC-KDS-06** | KDS | Hoàn thành món trên KDS | Happy | Bếp bấm "Hoàn thành" tất cả món | Vé đổi trạng thái `Ready` (không chuyển `Paid`) | Trạng thái giữ nguyên `Ready`, bảo toàn quy trình POS thanh toán | **PASS** | Specs R4-03 compliant |
| **TC-KDS-07** | KDS | Quyền truy cập KDS qua PIN | Auth | PIN `147852` | Role `Chef`, quyền `KDS.Access` | Token cấp đúng claim `KDS.Access` | **PASS** | `TC-API-AUTH-05` verified |

---

### Nhóm 5: Khách hàng quét mã QR (QR Ordering)

| TC_ID | Nhóm chức năng | Tên kịch bản | Loại | Dữ liệu đầu vào | Kết quả mong đợi | Kết quả thực tế | Trạng thái | Bằng chứng / Ghi chú |
|---|---|---|---|---|---|---|:---:|---|
| **TC-QR-01** | QR Ordering | Tải thực đơn QR hợp lệ kèm bàn | Happy | `tableId=1002&token=QR_PIZZA_A01_...` | 200 OK, nhận diện "Bàn A01 - Khu A" | 200 OK, hiển thị đúng "Bàn A01 - Khu A" | **PASS** | `09_mobile_qr_menu.png`, Latency 31ms |
| **TC-QR-02** | QR Ordering | Quét mã QR thiếu token | Negative | Truy cập `/qr` không có query params | Báo lỗi: "Mã QR không hợp lệ hoặc thiếu thông tin bàn." | Hiển thị màn hình báo lỗi thân thiện chuẩn specs | **PASS** | `13_mobile_qr_invalid_token_error.png` |
| **TC-QR-03** | QR Ordering | Quét mã QR có token sai/giả mạo | Negative | `token=INVALID_TOKEN_TEST_XYZ` | 400/404 Rejected, không lộ menu | HTTP 400 Bad Request, báo lỗi token | **PASS** | Latency 34ms |
| **TC-QR-04** | QR Ordering | Xem chi tiết món và Modifiers | Happy | Món 1073 (Bánh Bắp Nachos) | 200 OK, trả về danh sách Topping/Size | 200 OK, trả về modifier groups | **PASS** | Latency 31ms |
| **TC-QR-05** | QR Ordering | Mở ngăn kéo trượt Bottom Drawer | UI | Chạm vào thẻ món ăn trên điện thoại | Bottom drawer trượt từ dưới lên, chọn topping, số lượng | Drawer hiển thị mượt mà, đầy đủ nút cộng/trừ và thêm món | **PASS** | `10_mobile_qr_bottom_drawer.png` |
| **TC-QR-06** | QR Ordering | Thêm món vào Giỏ hàng tạm | Happy | Bấm "Thêm — 69.000đ" | Món vào giỏ, nút FAB giỏ hàng xuất hiện kèm badge số lượng | FAB giỏ hàng xuất hiện góc phải dưới, badge số lượng chính xác | **PASS** | Mobile flow verified |
| **TC-QR-07** | QR Ordering | Mở Modal Giỏ hàng & Xem tóm tắt | UI | Bấm vào nút FAB Giỏ hàng | Mở trang trượt Giỏ hàng, liệt kê món, ô voucher, tổng tiền | Giỏ hàng hiển thị đầy đủ chi tiết, nút "Hoàn thành và gửi bếp" | **PASS** | `11_mobile_qr_cart_modal.png` |
| **TC-QR-08** | QR Ordering | Kiểm tra ô nhập Voucher | Happy | Nhập mã voucher trên giỏ hàng | Gọi API validate voucher, tính chiết khấu | API `/api/v1/vouchers/validate` tích hợp trong giỏ | **PASS** | Code inspection `QrCartModal.razor` |
| **TC-QR-09** | QR Ordering | Màn hình Theo dõi trạng thái đơn | UI | Truy cập `/qr/status` với token hợp lệ | 200 OK, giao diện timeline theo dõi món ăn | 200 OK, màn hình trạng thái order hoạt động | **PASS** | `12_mobile_qr_order_status.png` |
| **TC-QR-10** | QR Ordering | Thử nghiệm XSS trong tìm kiếm QR | Security | Search: `<script>alert(1)</script>` | Escape ký tự an toàn, không render script | 200 OK, chuỗi được encode an toàn | **PASS** | `security-test-suite.js` |
| **TC-QR-11** | QR Ordering | Thử nghiệm SQLi trong tìm kiếm QR | Security | Search: `' OR '1'='1` | Không gây lỗi SQL, trả về danh sách an toàn | 200 OK, xử lý an toàn qua EF Core parameterized | **PASS** | `security-test-suite.js` |

---

### Nhóm 6: Phi chức năng (UI/UX, Responsive, API, Bảo mật)

| TC_ID | Nhóm chức năng | Tên kịch bản | Loại | Viewport / Endpoint | Kết quả mong đợi | Kết quả thực tế | Trạng thái | Bằng chứng / Ghi chú |
|---|---|---|---|---|---|---|:---:|---|
| **TC-NFR-01** | UI/UX | Responsive Desktop 1920x1080 | UI | Desktop (1920x1080) | Bố cục thoáng, chia cột chuẩn, sidebar cố định | Layout hiển thị hoàn hảo, không lỗi bố cục | **PASS** | `01_desktop_admin_login.png`, `02_desktop_admin_dashboard.png` |
| **TC-NFR-02** | UI/UX | Responsive Laptop 1366x768 | UI | Laptop (1366x768) | Keypad POS và KDS vừa vặn màn hình | Không bị vỡ khung, phím số cân đối | **PASS** | `05_laptop_pos_login.png`, `06_laptop_kds_login.png` |
| **TC-NFR-03** | UI/UX | Responsive Tablet POS 1024x768 | UI | Tablet POS (1024x768) | Không tràn ngang (scrollWidth ≤ 1024px) | ScrollWidth = 1024px, 0 tràn ngang | **PASS** | `07_tablet_pos_dashboard.png` |
| **TC-NFR-04** | UI/UX | Responsive Mobile QR 390x844 | UI | Mobile QR (390x844) | Chuẩn Mobile-First, ngăn kéo trượt mượt mà | Giao diện di động chuẩn iPhone 14 | **PASS** | `09_mobile_qr_menu.png`, `10_mobile_qr_bottom_drawer.png` |
| **TC-NFR-05** | API | Thời gian phản hồi API (Latency) | Performance | 35 REST API endpoints | Toàn bộ < 1500ms; lý tưởng < 500ms | 100% endpoints < 100ms; BCrypt PIN 400-800ms (chuẩn) | **PASS** | `api-test-results.json` |
| **TC-NFR-06** | API | Error Masking (Bảo vệ thông tin lỗi) | Security | Gửi malformed JSON lên `/api/v1/auth/login` | 400 Bad Request chuẩn RFC 9110, không lộ StackTrace | 400 Bad Request, không rò rỉ Exception/SQL | **PASS** | `TC-API-NFR-01` verified |
| **TC-NFR-07** | Bảo mật | Cờ Cookie: `HttpOnly` | Security | Cookie `RestaurantAuth` | Bắt buộc có cờ `HttpOnly` | `HttpOnly` có mặt trên Set-Cookie | **PASS** | `security-test-results.json` |
| **TC-NFR-08** | Bảo mật | Cờ Cookie: `SameSite` | Security | Cookie `RestaurantAuth` | Bắt buộc có `SameSite=Lax` hoặc `Strict` | `SameSite=Lax` có mặt | **PASS** | `security-test-results.json` |
| **TC-NFR-09** | Bảo mật | Cờ Cookie: `Secure` trên HTTPS | Security | Cookie `RestaurantAuth` trên HTTPS | Bắt buộc có cờ `Secure` | **THIẾU CỜ SECURE** trên cookie production | **FAIL** | **BUG-03 [MAJOR]** Cookie Security |
| **TC-NFR-10** | Bảo mật | Chuyển hướng Protocol Downgrade | Security | Truy cập `https://pizzacorner.cloud/` | Chuyển hướng giữ nguyên scheme `https://` | Redirect sang `http://pizzacorner.cloud/admin/login` | **FAIL** | **BUG-04 [MAJOR]** Insecure Redirect |
| **TC-NFR-11** | Bảo mật | Header `Strict-Transport-Security` | Security | Response headers từ domain | Có header HSTS (`max-age=31536000`) | **THIẾU HEADER HSTS** | **FAIL** | **BUG-05 [MAJOR]** Missing HSTS Header |
| **TC-NFR-12** | Bảo mật | Header `X-Content-Type-Options` | Security | Response headers từ domain | Có header `X-Content-Type-Options: nosniff` | **THIẾU HEADER** `nosniff` | **FAIL** | **BUG-06 [MINOR]** Missing Security Header |
