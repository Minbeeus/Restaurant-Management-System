# BÁO CÁO KIỂM THỬ TỔNG HỢP & ĐÁNH GIÁ VẬN HÀNH (QA SUMMARY AUDIT REPORT)
## Hệ thống Restaurant Management System (Pizza Corner RMS)
**Mục tiêu đánh giá:** Môi trường Production thực tế tại `https://pizzacorner.cloud`  
**Ngày phát hành:** 24/11/2026  
**Chủ trì kiểm định:** Senior QA Lead, SDET & Security Engineer  
**Quyết định Go-Live:** ⚠️ **CONDITIONAL GO (ĐỦ ĐIỀU KIỆN VẬN HÀNH KÈM ĐIỀU KIỆN KHẮC PHỤC CÁC LỖI BẢO MẬT P0/P1)**

---

## 1. TỔNG HỢP KẾT QUẢ KIỂM ĐỊNH (EXECUTIVE SUMMARY)

Đội ngũ QA & Security đã tiến hành đợt kiểm thử và thẩm định toàn diện (Comprehensive Production Audit) trực tiếp trên môi trường Production của hệ thống Restaurant Management System tại `https://pizzacorner.cloud`.

Quá trình kiểm thử kết hợp giữa **mã nguồn kiểm thử tự động (Automation Suites - Playwright E2E, REST API Contract, OWASP Security Audit)** và **khảo sát tương tác thực tế qua Trình duyệt (Browser Inspection & Responsive Viewports)**, tuân thủ tuyệt đối quy tắc an toàn Production (Prefix `[QA_TEST]` và dọn dẹp sạch sẽ 100% dữ liệu thử nghiệm).

### Bảng thống kê tỷ lệ Pass / Fail theo từng nhóm chức năng

| # | Nhóm chức năng (Functional Module) | Tổng TC | PASS | FAIL | BLOCKED | Tỷ lệ Đạt (%) | Đánh giá |
|:---:|---|:---:|:---:|:---:|:---:|:---:|:---:|
| **1** | Xác thực & Phân quyền (Auth & RBAC) | 14 | 14 | 0 | 0 | 100.0% | Xuất sắc |
| **2** | Quản trị hệ thống (Admin Site - BOH) | 16 | 14 | 2 | 0 | 87.5% | Tốt (Cần vá API Tables) |
| **3** | Bán hàng tại quầy (POS Site) | 12 | 12 | 0 | 0 | 100.0% | Xuất sắc |
| **4** | Màn hình Bếp (KDS) | 7 | 7 | 0 | 0 | 100.0% | Xuất sắc |
| **5** | Khách hàng quét mã QR (QR Ordering) | 11 | 11 | 0 | 0 | 100.0% | Xuất sắc |
| **6** | Phi chức năng (Responsive, API, Bảo mật) | 12 | 8 | 4 | 0 | 66.7% | Trung bình (Cần fix Headers/SSL) |
| **Σ** | **TOÀN BỘ HỆ THỐNG** | **72** | **66** | **6** | **0** | **91.7%** | **ĐẠT TIÊU CHUẨN CHỨC NĂNG** |

---

## 2. DANH SÁCH LỖI & PHÁT HIỆN BẢO MẬT (BUG & VULNERABILITY INVENTORY)

Dưới đây là danh sách đầy đủ các vấn đề phát hiện được phân loại chi tiết theo chuẩn mức độ nghiêm trọng:

```
┌────────────────────────────────────────────────────────────────────────┐
│                        BUG SEVERITY PYRAMID                            │
│  [CRITICAL / BLOCKER] : 1 (Lộ qrToken toàn bộ bàn qua API công khai)  │
│  [MAJOR]              : 4 (Lộ System Settings, Missing Secure Cookie,  │
│                            Insecure HTTP Redirect, Missing HSTS)       │
│  [MINOR]              : 2 (Missing nosniff Header, Lệch branding tên) │
└────────────────────────────────────────────────────────────────────────┘
```

---

### BUG-01 [CRITICAL] — Rò rỉ thông tin nhạy cảm: API `/api/v1/tables` cho phép truy cập ẩn danh và làm lộ toàn bộ mã `qrToken` của nhà hàng
* **Phân loại:** Broken Access Control / Sensitive Data Exposure (OWASP Top 10 - A01:2021)
* **Vị trí / Endpoint:** `GET https://pizzacorner.cloud/api/v1/tables`
* **Mã nguồn liên quan:** `src/Restaurant.WebAPI/Controllers/TablesController.cs` (Dòng 25: `[AllowAnonymous]`)
* **Mô tả chi tiết:**
  Endpoint `GET /api/v1/tables` được đánh dấu thuộc tính `[AllowAnonymous]`. Bất kỳ người dùng ẩn danh nào ngoài internet, không cần đăng nhập hay token, đều có thể gửi HTTP GET và nhận về toàn bộ danh sách 34 bàn ăn kèm theo các thông số: ID, tên bàn, khu vực, vị trí X/Y, và đặc biệt là **chuỗi bí mật `qrToken`** (ví dụ: `QR_PIZZA_A01_8334d00bc36445c094673576aedaa575`).
* **Hậu quả & Rủi ro:**
  Kẻ tấn công có thể dễ dàng viết script thu thập toàn bộ `qrToken` của tất cả các bàn trong quán. Từ đó, kẻ tấn công có thể ngồi từ xa gọi đơn hàng ảo hàng loạt vào bất kỳ bàn nào đang có khách hoặc bàn trống, gây rối loạn vận hành nhà hàng, làm bếp nấu món lãng phí nguyên vật liệu.
* **Các bước tái hiện:**
  1. Mở terminal, không cần đăng nhập tài khoản.
  2. Chạy lệnh: `curl -s https://pizzacorner.cloud/api/v1/tables`
  3. Quan sát kết quả: Trả về HTTP 200 OK kèm danh sách mảng JSON chứa đầy đủ trường `qrToken` của 34 bàn.
* **Bằng chứng:** Kết quả kiểm thử `TC-API-ADM-05` và `SEC-BAC-01-tables` trong `security-test-results.json`.
* **Biện pháp khắc phục (Remediation):**
  1. Thêm thuộc tính `[Authorize]` trên `GET /api/v1/tables` để chỉ cho phép nhân viên có phiên hợp lệ (Admin, Manager, Cashier) được xem toàn bộ danh sách bàn và `qrToken`.
  2. Đối với khách hàng gọi món tại bàn, chỉ sử dụng endpoint ẩn danh `GET /api/v1/qr/menu?tableId={id}&token={token}` đã được kiểm tra token riêng biệt.

---

### BUG-02 [MAJOR] — API Cài đặt hệ thống `/api/v1/system/settings` cho phép truy cập không cần xác thực
* **Phân loại:** Broken Access Control / Information Disclosure (OWASP A01:2021)
* **Vị trí / Endpoint:** `GET https://pizzacorner.cloud/api/v1/system/settings`
* **Mã nguồn liên quan:** `src/Restaurant.WebAPI/Controllers/SystemController.cs` (Dòng 22)
* **Mô tả chi tiết:**
  Endpoint đọc cấu hình hệ thống `GET /api/v1/system/settings` không yêu cầu xác thực JWT Bearer, cho phép người dùng bên ngoài đọc toàn bộ thông tin nội bộ của nhà hàng: Tên pháp nhân, mã số thuế (TaxNumber), địa chỉ, số điện thoại, tỷ lệ VAT mặc định, tỷ lệ phí dịch vụ, và các cờ cấu hình nghiệp vụ (`EnableAutoSendKitchen`, `EnableTableTimer`).
* **Các bước tái hiện:**
  1. Chạy lệnh: `curl -s https://pizzacorner.cloud/api/v1/system/settings`
  2. Quan sát kết quả: Trả về HTTP 200 OK với đầy đủ dữ liệu cấu hình kinh doanh.
* **Biện pháp khắc phục (Remediation):**
  Thêm `[Authorize(Roles = SystemConstants.Roles.AdminOrManager)]` trên endpoint `GET /api/v1/system/settings`. Nếu khách hàng QR chỉ cần thông tin tên quán và VAT, tạo một DTO riêng chỉ chứa các trường công khai tối thiểu.

---

### BUG-03 [MAJOR] — Cookie phiên đăng nhập `RestaurantAuth` thiếu cờ bảo mật `Secure` trên môi trường HTTPS
* **Phân loại:** Insecure Session Management / Cookie Hijacking (OWASP A07:2021)
* **Vị trí / Cookie:** Cookie `RestaurantAuth` sinh ra từ `https://pizzacorner.cloud/Account/Login`
* **Mã nguồn liên quan:** `src/Restaurant.Web/Program.cs` & Cấu hình Reverse Proxy Nginx
* **Mô tả chi tiết:**
  Hệ thống chạy trên giao thức HTTPS an toàn (`https://pizzacorner.cloud`), tuy nhiên Header `Set-Cookie` trả về của `RestaurantAuth` chỉ có:
  `Set-Cookie: RestaurantAuth=...; expires=...; path=/; samesite=lax; httponly`  
  **Hoàn toàn thiếu cờ `secure`!**
* **Nguyên nhân cốt lõi (Root Cause):**
  Do Nginx Reverse Proxy chuyển tiếp kết nối SSL Termination xuống Kestrel qua cổng nội bộ HTTP, nhưng không cấu hình đầy đủ `proxy_set_header X-Forwarded-Proto $scheme;` và ASP.NET Core chưa kích hoạt `app.UseForwardedHeaders()`. Do đó, Kestrel hiểu lầm đây là kết nối HTTP thông thường nên không gắn cờ `Secure` cho cookie.
* **Hậu quả & Rủi ro:**
  Trình duyệt người dùng có thể gửi cookie này qua các liên kết HTTP không mã hóa trong cùng mạng Wi-Fi công cộng của nhà hàng, dẫn đến nguy cơ bị bắt gói tin (Sniffing) và chiếm đoạt phiên làm việc của Quản trị viên/Thu ngân.
* **Biện pháp khắc phục (Remediation):**
  1. Trong `Program.cs` của `Restaurant.Web`: Cấu hình rõ ràng chính sách cookie:
     ```csharp
     builder.Services.ConfigureApplicationCookie(options => {
         options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
         options.Cookie.HttpOnly = true;
         options.Cookie.SameSite = SameSiteMode.Lax;
     });
     ```
  2. Bổ sung `app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto });`.

---

### BUG-04 [MAJOR] — Chuyển hướng Protocol Downgrade: Truy cập HTTPS bị chuyển hướng sang HTTP
* **Phân loại:** Cryptographic Failures / Transport Security (OWASP A02:2021)
* **Vị trí:** `https://pizzacorner.cloud/`
* **Mô tả chi tiết:**
  Khi người dùng truy cập trang chủ qua HTTPS `https://pizzacorner.cloud/`, máy chủ trả về mã HTTP `302 Found` với Header chuyển hướng:
  `Location: http://pizzacorner.cloud/admin/login`  
  Thay vì giữ nguyên giao thức an toàn `https://`, đường dẫn chuyển hướng lại hạ cấp xuống giao thức `http://` không bảo mật.
* **Hậu quả & Rủi ro:**
  Làm gián đoạn trải nghiệm người dùng, kích hoạt cảnh báo "Not Secure" trên trình duyệt Chrome/Edge, và mở ra nguy cơ tấn công hạ cấp giao thức SSL Stripping.
* **Biện pháp khắc phục (Remediation):**
  Trong cấu hình file `/etc/nginx/sites-available/pizzacorner.cloud`:
  Đảm bảo trong khối `location /`:
  ```nginx
  proxy_set_header X-Forwarded-Proto https;
  proxy_set_header X-Forwarded-Scheme https;
  proxy_set_header Host $host;
  ```

---

### BUG-05 [MAJOR] — Thiếu Header bảo mật `Strict-Transport-Security` (HSTS)
* **Phân loại:** Security Misconfiguration (OWASP A05:2021)
* **Vị trí:** Tất cả các phản hồi HTTP từ `https://pizzacorner.cloud`
* **Mô tả chi tiết:**
  Máy chủ chưa cấu hình header HSTS. Trình duyệt không được hướng dẫn bắt buộc phải luôn sử dụng HTTPS khi kết nối đến domain `pizzacorner.cloud`.
* **Biện pháp khắc phục (Remediation):**
  Thêm header vào cấu hình Nginx hoặc ASP.NET Core middleware:
  `add_header Strict-Transport-Security "max-age=31536000; includeSubDomains" always;`

---

### BUG-06 [MINOR] — Thiếu Header bảo vệ `X-Content-Type-Options: nosniff`
* **Phân loại:** Security Misconfiguration (OWASP A05:2021)
* **Vị trí:** HTTP Response Headers
* **Mô tả chi tiết:**
  Thiếu header ngăn chặn trình duyệt tự ý đoán định dạng file (MIME-type sniffing).
* **Biện pháp khắc phục (Remediation):**
  Thêm header vào Nginx:
  `add_header X-Content-Type-Options "nosniff" always;`

---

### BUG-07 [MINOR] — Không đồng nhất nhận diện thương hiệu giữa Tên miền và Giao diện
* **Phân loại:** UI/UX & Branding Consistency
* **Vị trí:** Giao diện Admin Login, Header POS, Header QR Menu
* **Mô tả chi tiết:**
  Tên miền chính thức của hệ thống là `pizzacorner.cloud` (chữ **Corner** có chữ "r"), nhưng toàn bộ văn bản hiển thị trên thanh tiêu đề, thẻ alt logo, và lời chào khách hàng đều ghi là:
  `"Pizza Conner - Hệ thống Quản lý Nhà hàng"`, `"Pizza Conner - BOH Administration"`, `"Tìm món ngon tại Pizza Conner..."` (chữ **Conner** dùng 2 chữ "n").
* **Biện pháp khắc phục (Remediation):**
  Điều chỉnh file tài nguyên ngôn ngữ localization `SharedResources.resx` hoặc text tĩnh để thống nhất chuẩn thương hiệu: **Pizza Corner**.

---

## 3. ĐÁNH GIÁ CHẤT LƯỢNG PHI CHỨC NĂNG (NON-FUNCTIONAL ASSESSMENT)

### 3.1 Hiệu năng & Độ trễ API (Performance & Latency)
* Toàn bộ 35 API endpoints được kiểm thử đều có thời gian phản hồi xuất sắc:
  * Các API truy vấn dữ liệu (`Dashboard`, `Tables`, `Reports`, `Menu`, `QR`): Đạt trung bình **30ms – 60ms** (Vượt xa tiêu chuẩn yêu cầu < 500ms).
  * API mã hóa / xác thực PIN (`VerifyManagerPin`, `PinLogin`): Đạt **400ms – 820ms**. Đây là độ trễ lý tưởng được thiết kế có chủ đích của thuật toán **BCrypt** nhằm chống lại tấn công vét cạn (Brute-force attack).
  * Không có bất kỳ endpoint nào vượt ngưỡng cảnh báo 1500ms.

### 3.2 Khả năng che giấu lỗi hệ thống (Error Masking)
* Kiểm tra việc gửi payload sai cú pháp (Malformed JSON) hoặc endpoint không tồn tại:
  * Máy chủ trả về chuẩn RFC 9110 (`400 Bad Request`, `404 Not Found`).
  * Hoàn toàn không rò rỉ mã lỗi nội bộ, Stack Trace C# / .NET, hay cấu trúc câu lệnh SQL Server.

### 3.3 Đánh giá hiển thị đa thiết bị (Responsive Viewports)
* **Desktop (1920x1080):** Giao diện Admin BOH chia cột khoa học, biểu đồ và chỉ số KPI hiển thị trực quan, mặt bằng kéo thả bàn ăn rộng rãi, không đè chữ/icon.
* **Laptop (1366x768):** Màn hình POS Login và KDS Login hiển thị gọn gàng, bàn phím số bấm nhạy, không xuất hiện thanh cuộn trang bất thường.
* **Tablet POS (1024x768):** Giao diện Thu ngân tại quầy đạt chuẩn touch target (≥ 44px). Độ rộng `scrollWidth = 1024px`, hoàn toàn không có lỗi tràn cuộn ngang màn hình.
* **Mobile QR (390x844):** Tối ưu hóa hoàn hảo cho thiết bị di động (iPhone / Android). Ngăn kéo trượt (Bottom Drawer) mở mượt mà, phân loại topping rõ ràng, giỏ hàng cố định dưới chân trang trực quan.

---

## 4. CHỨNG NHẬN AN TOÀN VÀ DỌN DẸP DỮ LIỆU PRODUCTION
* **Quy tắc an toàn đã thực hiện:**
  * 100% dữ liệu tạo mới phục vụ kiểm thử mang tiền tố `[QA_TEST]`.
  * Đã thực thi kịch bản dọn dẹp tự động qua API DELETE (`TC-API-ADM-12c`).
  * Đã kiểm tra đối soát độc lập qua API `GET /api/v1/tables`: Xác nhận **0 bản ghi `[QA_TEST]` còn sót lại**.
  * Không làm ảnh hưởng đến bất kỳ đơn hàng thật, bàn ăn thật hay dữ liệu kinh doanh của nhà hàng.

---

## 5. KẾT LUẬN & ĐÁNH GIÁ MỨC ĐỘ SẴN SÀNG VẬN HÀNH (GO-LIVE VERDICT)

### Kết luận đánh giá:
# ⚠️ CONDITIONAL GO (VẬN HÀNH KÈM ĐIỀU KIỆN)

Hệ thống **Restaurant Management System (Pizza Corner RMS)** đã hoàn thiện rất tốt về mặt logic nghiệp vụ, tính năng kinh doanh, trải nghiệm người dùng trên đa nền tảng, và độ trễ phản hồi cực nhanh. Tỷ lệ Pass chức năng đạt **91.7%**.

Tuy nhiên, trước khi mở rộng vận hành quy mô lớn cho toàn bộ khách hàng và nhân viên, bắt buộc phải khắc phục các lỗ hổng an ninh cấp bách theo lộ trình ưu tiên dưới đây:

### Lộ trình ưu tiên khắc phục (Remediation Roadmap):

1. **Ưu tiên P0 (Khắc phục ngay trong 24h - Bắt buộc trước khi mở QR Ordering rộng rãi):**
   * **BUG-01:** Thêm thuộc tính `[Authorize]` trên `GET /api/v1/tables` để chặn triệt để việc lộ chuỗi bí mật `qrToken` của các bàn ra ngoài internet.
   * **BUG-03:** Cấu hình `Cookie.SecurePolicy = CookieSecurePolicy.Always` và `UseForwardedHeaders` để đảm bảo cookie `RestaurantAuth` có cờ `Secure`.

2. **Ưu tiên P1 (Khắc phục trong 48h):**
   * **BUG-04:** Sửa cấu hình Nginx Reverse Proxy để giữ nguyên giao thức HTTPS khi chuyển hướng, chấm dứt việc 302 redirect về `http://`.
   * **BUG-02:** Khóa quyền endpoint `GET /api/v1/system/settings`.
   * **BUG-05:** Kích hoạt header `Strict-Transport-Security` trên Nginx.

3. **Ưu tiên P2 (Khắc phục trong Sprint tới):**
   * **BUG-06:** Thêm header `X-Content-Type-Options: nosniff`.
   * **BUG-07:** Đồng bộ thống nhất chữ "Pizza Corner" trên toàn bộ UI/UX và tài liệu.
