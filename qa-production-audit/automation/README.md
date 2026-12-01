# HƯỚNG DẪN CÀI ĐẶT & CHẠY BỘ TEST TỰ ĐỘNG (QA AUTOMATION GUIDE)
## Hệ thống Restaurant Management System (Pizza Corner RMS)
**Mục tiêu kiểm thử:** Môi trường Production trực tiếp tại `https://pizzacorner.cloud`  
**Công nghệ:** Node.js (v22+), Playwright (v1.65+), Chrome/Chromium Headless, Fetch API  
**Tác giả:** Senior QA Lead, SDET & Security Engineer  

---

## 1. TỔNG QUAN BỘ MÃ NGUỒN TEST TỰ ĐỘNG
Thư mục `qa-production-audit/automation/` chứa toàn bộ mã nguồn kiểm thử tự động toàn diện được thiết kế độc lập, có khả năng chạy lại (repeatable) bất kỳ lúc nào trên môi trường Production mà không gây gián đoạn hay phá hủy dữ liệu:

```text
qa-production-audit/automation/
├── api/
│   └── api-test-suite.js            # Kiểm thử REST API, Contract, HTTP Status, Độ trễ & Error Masking
├── security/
│   └── security-test-suite.js       # Kiểm thử bảo mật OWASP Top 10 phi phá hoại (RBAC, IDOR, Cookies, Headers, SQLi/XSS)
├── e2e/
│   └── e2e-ui-responsive-suite.js   # Kiểm thử E2E & Responsive trên 4 Viewport với Playwright
├── test-data/
│   ├── test-credentials.json        # Thông tin tài khoản, PIN, URL và cấu hình Viewport
│   └── test-scenarios.json          # Mẫu dữ liệu test (Valid, Negative, Boundary, Security payloads)
├── package.json                     # Quản lý dependencies & npm scripts thực thi
└── README.md                        # Tài liệu hướng dẫn này
```

---

## 2. YÊU CẦU MÔI TRƯỜNG & TIỀN ĐIỀU KIỆN (PREREQUISITES)
1. **Node.js**: Phiên bản 18 trở lên (đã kiểm định tốt trên Node.js v22.20.0).
2. **Trình duyệt**: Google Chrome hoặc Microsoft Edge có sẵn trên máy (Playwright sử dụng Google Chrome có sẵn qua kênh `channel: 'chrome'`).
3. **Kết nối mạng**: Kết nối Internet ổn định đến `https://pizzacorner.cloud`.

---

## 3. HƯỚNG DẪN CÀI ĐẶT (INSTALLATION)
Mở terminal (PowerShell hoặc Bash) tại thư mục `qa-production-audit/automation/` và chạy:

```bash
cd qa-production-audit/automation
npm install
```

---

## 4. HƯỚNG DẪN CHẠY CÁC BỘ TEST (TEST EXECUTION COMMANDS)

### 4.1 Chạy toàn bộ tất cả các bộ test (All-in-One)
Lệnh này sẽ thực thi tuần tự bộ API Test -> Security Test -> E2E & Responsive Test:
```bash
npm run test:all
```

### 4.2 Chạy riêng rẽ từng bộ test

* **Kiểm thử REST API & Contract Status Code:**
  ```bash
  npm run test:api
  # Hoặc: node api/api-test-suite.js
  ```
  * *Nội dung kiểm tra:* Đăng nhập Admin, PIN Quản lý/Thu ngân/Đầu bếp, Dashboard BOH, Báo cáo, Floorplan, KDS tickets, QR menu, và đo thời gian phản hồi (ngưỡng cảnh báo > 1500ms).

* **Kiểm thử Bảo mật phi phá hoại (Security Audit - OWASP Top 10):**
  ```bash
  npm run test:security
  # Hoặc: node security/security-test-suite.js
  ```
  * *Nội dung kiểm tra:* Broken Access Control (RBAC 401/403), IDOR, cờ Cookie (`HttpOnly`, `Secure`, `SameSite`), Security Headers (CSP, X-Frame-Options, HSTS), chuyển hướng HTTP downgrade, và các probe SQLi/XSS.

* **Kiểm thử E2E & Responsive 4 Viewport (Playwright):**
  ```bash
  npm run test:e2e
  # Hoặc: node e2e/e2e-ui-responsive-suite.js
  ```
  * *Nội dung kiểm tra:*
    * Desktop (`1920x1080`): Đăng nhập Admin, Dashboard BOH, Floorplan, Báo cáo doanh thu & nút CSV.
    * Laptop (`1366x768`): Bàn phím số POS Shared Login, KDS Screen.
    * Tablet POS (`1024x768`): Bố cục Thu ngân tại quầy, Customer Display, kiểm tra cuộn ngang (scrollWidth).
    * Mobile QR (`390x844`): Tự động nhận diện bàn A01, Bottom Drawer chọn món, Topping, Giỏ hàng, Modal nhập SĐT tích điểm, Trang trạng thái đơn, và Xử lý lỗi khi mã QR thiếu token.

---

## 5. KẾT QUẢ & BẰNG CHỨNG KIỂM THỬ (TEST ARTIFACTS & EVIDENCE)
Sau khi chạy xong, toàn bộ kết quả chi tiết sẽ được tự động ghi lại tại thư mục `qa-production-audit/evidence/`:
* `evidence/api-test-results.json`: Báo cáo chi tiết từng API endpoint, status code, latency (ms).
* `evidence/security-test-results.json`: Báo cáo chi tiết các lỗi bảo mật và cảnh báo cấu hình.
* `evidence/e2e-test-results.json`: Báo cáo các kịch bản UI/UX và responsive.
* `evidence/*.png`: Ảnh chụp màn hình bằng chứng thực tế tại từng viewport:
  * `01_desktop_admin_login.png`
  * `02_desktop_admin_dashboard.png`
  * `03_desktop_admin_tables.png`
  * `04_desktop_admin_revenue_report.png`
  * `05_laptop_pos_login.png`
  * `06_laptop_kds_login.png`
  * `07_tablet_pos_dashboard.png`
  * `08_tablet_customer_display.png`
  * `09_mobile_qr_menu.png`
  * `10_mobile_qr_bottom_drawer.png`
  * `11_mobile_qr_cart_modal.png`
  * `12_mobile_qr_order_status.png`
  * `13_mobile_qr_invalid_token_error.png`

---

## 6. QUY TẮC AN TOÀN PRODUCTION & DỌN DẸP
* Bộ script tuân thủ nghiêm ngặt quy tắc an toàn:
  * Chỉ tạo thực thể kiểm thử mang tiền tố `[QA_TEST]`.
  * Bộ `api-test-suite.js` tích hợp sẵn kịch bản vòng đời (`TC-API-ADM-12`): Sau khi tạo thử nghiệm `[QA_TEST] Bàn Audit 99`, script lập tức thực hiện lệnh `DELETE` dọn dẹp sạch sẽ khỏi cơ sở dữ liệu Production.
  * Không làm biến đổi dữ liệu thực tế của nhà hàng.
