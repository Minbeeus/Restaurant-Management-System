# KẾ HOẠCH KIỂM THỬ TOÀN DIỆN MÔI TRƯỜNG PRODUCTION (MASTER TEST PLAN)
## Hệ thống Restaurant Management System (Pizza Corner / Pizza Conner)
**Target Production URL:** `https://pizzacorner.cloud`  
**Tiêu chuẩn áp dụng:** IEEE 829 / ISO 29119 / OWASP Top 10 / W3C Mobile Responsive  
**QA Lead & Security Auditor:** Senior QA Lead, SDET & Security Engineer  
**Ngày lập kế hoạch:** 24/11/2026  
**Phiên bản:** v1.0.0-PROD-AUDIT  

---

## 1. MỤC TIÊU KIỂM THỬ (TEST OBJECTIVES)
1. **Kiểm tra tính toàn vẹn chức năng (Functional Integrity):** Đảm bảo toàn bộ các luồng nghiệp vụ cốt lõi của nhà hàng (Xác thực, Quản trị BOH, Thu ngân POS, Màn hình bếp KDS, Khách hàng tự gọi món QR) vận hành chính xác theo đúng tài liệu đặc tả kinh doanh (Specs).
2. **Kiểm tra tính phản hồi & hiển thị đa thiết bị (Responsive & Cross-Device UI/UX):** Xác thực giao diện hiển thị mượt mà, không vỡ layout, không đè icon/text, không tràn modal trên 4 viewport chuẩn: Desktop (1920x1080), Laptop (1366x768), Tablet POS (1024x768), Mobile QR (390x844).
3. **Kiểm tra hiệu năng & tính ổn định API (API Contract & Performance):** Đảm bảo các REST API endpoints phản hồi đúng HTTP status code (200, 201, 400, 401, 403, 404), thời gian phản hồi lý tưởng < 500ms, ngưỡng cảnh báo > 1500ms, không trả về 500 Internal Server Error và không rò rỉ stack trace.
4. **Kiểm tra tính an toàn phi phá hoại (Non-destructive Security Audit):** Đánh giá tính vững chắc của cơ chế phân quyền RBAC, kiểm tra IDOR, Cookie Flags (HttpOnly, Secure, SameSite), CSP/CORS, và khả năng phòng chống tấn công Injection/XSS mức kiểm tra xác thực dữ liệu đầu vào.
5. **Tuân thủ quy tắc an toàn Production (Production Safety Rules):** Tuyệt đối không xóa dữ liệu thực tế, chỉ tạo dữ liệu kiểm thử gắn tiền tố `[QA_TEST]`, và dọn dẹp sạch sẽ 100% dữ liệu phát sinh sau khi hoàn tất kiểm thử.

---

## 2. PHẠM VI KIỂM THỬ (SCOPE OF TESTING)

### 2.1 Trong phạm vi (In-Scope)
Hệ thống gồm 6 nhóm chức năng chạy trực tiếp trên `https://pizzacorner.cloud`:

* **Nhóm 1: Xác thực & Phân quyền (Auth & RBAC):**
  * Đăng nhập tài khoản Admin (`admin` / `Admin123!`) tại `/admin/login`.
  * Đăng nhập mã PIN tại `/login` và POS / KDS:
    * Quản lý ca (Manager PIN: `026478` - Văn Công Minh).
    * Thu ngân (Cashier PIN: `002007` - Văn Công Minh).
    * Đầu bếp (Chef PIN: `147852` - Văn Minh).
  * Khóa tài khoản sau 5 lần nhập sai mã PIN liên tiếp (Rate limit / Account Lockout 429).
  * Kiểm tra hết hạn phiên (Session expiration), cơ chế Cookie (`RestaurantAuth`) và Token JWT propagation.
  * Phân quyền truy cập chéo giữa các vai trò (Cashier không vào được Admin API/Page; Chef không vào được POS/Admin).

* **Nhóm 2: Quản trị hệ thống (Admin Site - BOH):**
  * Dashboard & Thống kê doanh thu, biểu đồ bán hàng, top món chạy, activity feed.
  * Quản lý Sơ đồ bàn (Floor Plan / Table Management): Kéo thả, cập nhật tọa độ bàn, sinh và tải file ảnh QR code của bàn.
  * Quản lý Thực đơn (Menu Management): Danh mục, Món ăn, Combo, Topping/Modifiers, Công thức (Recipe/BOM).
  * Quản lý Kho & Nhà cung cấp: Danh mục nguyên vật liệu, Nhà cung cấp, Phiếu nhập hàng, Kiểm kê.
  * Quản lý Nhân viên & Vai trò (Staff & Roles Management).
  * Quản lý Khuyến mãi (Voucher Management): Tạo voucher, điều kiện kích hoạt, thời hạn sử dụng.
  * Báo cáo Doanh thu & Xuất file CSV: Kiểm tra hiển thị bảng biểu, tính toán tổng, và độ tương thích UTF-8 BOM khi mở bằng Microsoft Excel.

* **Nhóm 3: Bán hàng tại quầy (POS Site):**
  * Đồng bộ sơ đồ bàn thực tế theo dữ liệu Admin.
  * Tạo đơn gọi món tại bàn (Dine-in) và đơn mang về (Takeaway).
  * Các thao tác nghiệp vụ: Chuyển bàn, Gộp bàn, Hủy món / Trả món (Void item) kèm lý do.
  * Áp dụng mã Voucher giảm giá và kiểm tra tính toán tổng tiền, chiết khấu, thuế VAT (8%).
  * Thanh toán đa phương thức: Tiền mặt (tính tiền thừa), VietQR động.
  * Modal In hóa đơn xem trước chuẩn K80 (Pre-bill preview không làm thay đổi trạng thái đơn hàng).
  * Quản lý ca làm việc (Shift Management: Mở ca, kiểm quỹ, chốt ca, đối soát doanh thu).
  * Màn hình phụ cho khách hàng (Customer Display: `/pos/customer-display`).

* **Nhóm 4: Màn hình Bếp (KDS):**
  * Tiếp nhận vé order thời gian thực (Real-time SignalR Hub).
  * Cập nhật trạng thái chế biến món ăn: Chờ làm (Pending) -> Đang nấu (Cooking) -> Hoàn thành (Done/Ready).
  * Tính năng đánh dấu Hết món (Sold Out) tại bếp và đồng bộ tức thời đến POS & QR Ordering.

* **Nhóm 5: Khách hàng tự gọi món qua mã QR (QR Ordering):**
  * Truy cập ẩn danh không cần tài khoản qua URL: `/order?tableId={id}&token={qrToken}` hoặc `/qr?tableId={id}&token={qrToken}`.
  * Duyệt thực đơn theo danh mục di động, tìm kiếm món, xem chi tiết và chọn Modifier/Topping.
  * Quản lý giỏ hàng tạm thời: Thêm, sửa số lượng, xóa món.
  * Nhập mã Voucher giảm giá trực tiếp trên giỏ hàng.
  * Nhập thông tin khách hàng (Tên, Số điện thoại) và gửi đơn (Submit Order).
  * Đồng bộ thông báo đơn mới tức thời lên màn hình Thu ngân POS và Màn hình Bếp KDS.

* **Nhóm 6: Phi chức năng (Non-Functional Requirements):**
  * **UI/UX & Responsive:** 4 kích thước (1920x1080, 1366x768, 1024x768, 390x844), lỗi Console JS, Blazor Circuit, SignalR reconnection.
  * **API & Contract:** HTTP Status code, cấu trúc phản hồi chuẩn `{ success, data, error, timestamp }`, độ trễ mạng (<1500ms).
  * **Bảo mật (Non-destructive Security):** RBAC bypass, Broken Access Control, IDOR, thuộc tính Cookie (`HttpOnly`, `Secure`, `SameSite`), cấu hình HTTPS/CORS, XSS/SQLi boundary input checks.

### 2.2 Ngoài phạm vi (Out-of-Scope)
* Tấn công từ chối dịch vụ (DoS / DDoS), brute-force spam số lượng lớn làm gián đoạn hạ tầng mạng.
* Xóa vĩnh viễn dữ liệu gốc, người dùng thật hoặc các danh mục đã có sẵn trên Production.
* Can thiệp vật lý vào máy in nhiệt POS K80 thực tế (sử dụng modal preview và log kiểm tra mô phỏng).

---

## 3. MÔI TRƯỜNG KIỂM THỬ (TEST ENVIRONMENT)
* **URL Production:** `https://pizzacorner.cloud`
* **Hạ tầng Web Server:** Nginx 1.24.0 (Ubuntu) đóng vai trò Reverse Proxy & SSL Termination.
* **Backend Runtime:** ASP.NET Core 9 / .NET 9.0 WebAPI & Blazor Server (.NET 9.0.314).
* **Database:** Microsoft SQL Server (EF Core 9 persistence).
* **Real-time Protocol:** ASP.NET Core SignalR WebSocket Hub (`/hubs/restaurant`).
* **Client Test Automation Platform:**
  * Node.js v22.20.0 + Playwright 1.65.1 (Chromium / Google Chrome).
  * PowerShell 7+ & cURL for API / Security probes.
  * Antigravity Browser Preview / Headless Automation.

---

## 4. CHIẾN LƯỢC KIỂM THỬ (TEST STRATEGY)

```
                    ┌───────────────────────────────────────────────┐
                    │     E2E UI & Cross-Device Responsive Test     │
                    │ (Playwright / Browser Preview 4 Viewports)   │
                    ├───────────────────────────────────────────────┤
                    │         Real-time SignalR Synchronization     │
                    │        (QR Order -> POS Alert -> KDS Cook)    │
                    ├───────────────────────────────────────────────┤
                    │           REST API & Contract Testing         │
                    │  (HTTP Status, Latency, Data Validation)      │
                    ├───────────────────────────────────────────────┤
                    │     Non-destructive Security Audit (OWASP)    │
                    │    (RBAC, IDOR, Cookie, XSS/SQLi boundaries)  │
                    └───────────────────────────────────────────────┘
```

1. **Kiểm thử chức năng (Functional Testing):**
   * *Happy Path:* Luồng thao tác chuẩn của người dùng từ đầu đến cuối.
   * *Negative Testing:* Nhập sai thông tin, thiếu trường bắt buộc, tài khoản không hợp lệ.
   * *Edge / Boundary Case:* Giá trị 0, số âm, số lượng tối đa, voucher hết hạn, chuỗi ký tự dài > 255 ký tự.
2. **Kiểm thử giao diện Responsive (Responsive & Cross-Device UI Testing):**
   * Viewport Desktop: `1920 x 1080` (Màn hình quản trị Admin BOH).
   * Viewport Laptop: `1366 x 768` (Màn hình làm việc laptop tiêu chuẩn).
   * Viewport Tablet POS: `1024 x 768` (Màn hình cảm ứng POS thu ngân tại quầy).
   * Viewport Mobile: `390 x 844` (iPhone 14 / Mobile standard cho khách quét QR).
3. **Kiểm thử API & Hiệu năng (API & Contract Testing):**
   * Kiểm tra mã trạng thái HTTP chuẩn.
   * Đo thời gian phản hồi (Response time). Nếu > 1500ms thì đánh dấu Warning cần tối ưu.
   * Kiểm tra không rò rỉ mã lỗi hệ thống (Stack trace, SQL queries, database table name).
4. **Kiểm thử bảo mật phi phá hoại (Non-destructive Security Audit):**
   * *Broken Access Control:* Thử truy cập endpoint Admin khi không có token, hoặc dùng token vai trò Cashier/Chef để gọi Admin API.
   * *IDOR:* Gọi API đổi trạng thái đơn hoặc xem hóa đơn của người dùng/bàn khác khi không có quyền.
   * *Cookie Flags:* Kiểm tra `RestaurantAuth` và `.AspNetCore.Antiforgery` có cờ `HttpOnly`, `Secure`, `SameSite` hay không.
   * *Injection Probe:* Thử nghiệm chuỗi đặc thù `<img src=x onerror=alert(1)>` hoặc `' OR 1=1 --` xem hệ thống có bị lỗi 500 hay thực thi script độc hại hay không.

---

## 5. TIÊU CHÍ VÀO / RA & ĐÁNH GIÁ (ENTRY & EXIT CRITERIA)

### 5.1 Tiêu chí bắt đầu (Entry Criteria)
* Hệ thống `https://pizzacorner.cloud` đang online và phản hồi HTTP 200/302.
* Có đủ 4 bộ thông tin tài khoản đăng nhập (Admin, Manager PIN, Cashier PIN, Chef PIN).
* Cấu trúc thư mục `qa-production-audit/` đã được thiết lập.

### 5.2 Tiêu chí hoàn thành (Exit Criteria)
* 100% các Test Case trong Ma trận kiểm thử được thực thi đầy đủ.
* Đã chạy toàn bộ bộ test tự động (E2E, API, Security) và thu thập log/screenshot đầy đủ.
* 100% dữ liệu tạo mới với tiền tố `[QA_TEST]` được dọn dẹp hoặc hủy thành công trên Production.
* Lập đầy đủ 4 tài liệu trong thư mục `qa-production-audit/docs/` theo đúng quy cách.
* Danh sách Bug được phân loại rõ ràng theo mức độ nghiêm trọng: `[Blocker]`, `[Critical]`, `[Major]`, `[Minor]`.

### 5.3 Tiêu chí tạm dừng / tiếp tục (Suspension & Resumption Criteria)
* *Tạm dừng:* Nếu máy chủ gặp sự cố sập nguồn hoặc trả về 502/503 Bad Gateway liên tục trong quá trình kiểm thử, phải lập tức dừng script tự động để bảo vệ máy chủ.
* *Tiếp tục:* Sau khi máy chủ ổn định trở lại và phản hồi bình thường.

---

## 6. MA TRẬN PHÂN BỔ TEST CASE THEO 6 NHÓM CHỨC NĂNG

| Nhóm | Tên phân hệ / Chức năng | Số lượng Test Case dự kiến | Loại kiểm thử chính | Tỷ trọng |
|---|---|---|---|---|
| **Group 1** | Xác thực & Phân quyền (Auth & RBAC) | 12 | Happy, Negative, Security | 18% |
| **Group 2** | Quản trị hệ thống (Admin Site) | 16 | Functional, Edge, UI, API | 24% |
| **Group 3** | Bán hàng tại quầy (POS Site) | 14 | E2E, Real-time, Business Logic | 20% |
| **Group 4** | Màn hình Bếp (KDS) | 8 | Real-time SignalR, State Machine | 12% |
| **Group 5** | Khách hàng quét mã QR (QR Ordering) | 10 | Mobile-First UI, Responsive, Cart | 14% |
| **Group 6** | Phi chức năng (Responsive, API, Security) | 8 | Responsive, OWASP Non-destructive | 12% |
| **TỔNG CỘNG** | **Toàn bộ hệ thống** | **68 Test Cases** | **Toàn diện** | **100%** |

---

## 7. QUY TRÌNH QUẢN LÝ DỮ LIỆU KIỂM THỬ TRÊN PRODUCTION
1. **Quy tắc định danh:** Tất cả các thực thể tạo mới (món ăn, voucher, bàn, order note, khách hàng...) bắt buộc chứa tiền tố `[QA_TEST]`, ví dụ:
   * Bàn: `[QA_TEST] Bàn Thử Nghiệm`
   * Món ăn: `[QA_TEST] Pizza Nấm Đặc Biệt`
   * Voucher: `[QA_TEST]_GIAM50K`
   * Tên khách hàng: `[QA_TEST] Nguyen Van A`
2. **Quy trình dọn dẹp (Cleanup Protocol):**
   * Đơn hàng kiểm thử sau khi tạo phải được chuyển sang trạng thái Cancelled / Hủy bỏ với lý do `[QA_TEST] Cleanup`.
   * Bàn ăn kiểm thử phải được xóa hoặc đưa về trạng thái trống (Available / status 0).
   * Voucher và Món ăn kiểm thử phải được xóa qua API DELETE hoặc chuyển trạng thái `isActive = false` / xóa mềm.
   * Lưu log báo cáo dọn dẹp chi tiết trong tài liệu kết quả kiểm thử.
