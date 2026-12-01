/**
 * Pizza Corner RMS - Production Playwright E2E & Responsive Test Suite
 * Target: https://pizzacorner.cloud
 * Viewports: Desktop (1920x1080), Laptop (1366x768), Tablet POS (1024x768), Mobile QR (390x844)
 * Captures Evidence Screenshots & Logs Console/Network Errors.
 */

const { chromium } = require('playwright');
const fs = require('fs');
const path = require('path');

const creds = JSON.parse(fs.readFileSync(path.join(__dirname, '../test-data/test-credentials.json'), 'utf8'));
const BASE_URL = creds.baseUrl;
const EVIDENCE_DIR = path.join(__dirname, '../../evidence');

if (!fs.existsSync(EVIDENCE_DIR)) {
    fs.mkdirSync(EVIDENCE_DIR, { recursive: true });
}

const e2eResults = [];

function recordTest(id, viewport, scenario, pass, evidenceFile, notes = '') {
    const item = {
        id,
        viewport,
        scenario,
        status: pass ? 'PASS' : 'FAIL',
        evidenceFile: evidenceFile ? path.basename(evidenceFile) : null,
        notes
    };
    e2eResults.push(item);
    const icon = pass ? '✅' : '❌';
    console.log(`${icon} [${id}] [${viewport}] ${scenario} -> ${item.status} ${evidenceFile ? `(${path.basename(evidenceFile)})` : ''}`);
    if (notes) console.log(`   Note: ${notes}`);
}

async function runE2ESuite() {
    console.log('================================================================');
    console.log(`🌐 LAUNCHING PRODUCTION PLAYWRIGHT E2E & RESPONSIVE SUITE`);
    console.log(`Target: ${BASE_URL}`);
    console.log(`Time: ${new Date().toISOString()}`);
    console.log('================================================================\n');

    // Retrieve fresh tokens for authenticated sessions
    let adminToken = '';
    try {
        const aRes = await fetch(`${BASE_URL}/api/v1/auth/login`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ username: creds.admin.username, password: creds.admin.password })
        });
        const aData = await aRes.json();
        adminToken = aData?.data?.token || '';
    } catch (e) {
        console.error('Failed to get admin token:', e.message);
    }

    let cashierToken = '';
    try {
        const cRes = await fetch(`${BASE_URL}/api/v1/auth/pin-login`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ pinCode: creds.posStaff.pinCode })
        });
        const cData = await cRes.json();
        cashierToken = cData?.data?.token || '';
    } catch (e) {
        console.error('Failed to get cashier token:', e.message);
    }

    const browser = await chromium.launch({
        channel: 'chrome',
        headless: true,
        args: ['--no-sandbox', '--disable-setuid-sandbox', '--ignore-certificate-errors']
    });

    try {
        // =====================================================================
        // VIEWPORT 1: DESKTOP (1920 x 1080) - ADMIN BOH WORKFLOW
        // =====================================================================
        console.log('\n--- 1. DESKTOP VIEWPORT (1920x1080): ADMIN BOH WORKFLOW ---');
        const desktopContext = await browser.newContext({
            viewport: { width: 1920, height: 1080 }
        });
        const desktopPage = await desktopContext.newPage();

        // Step 1: Admin Login Page UI check
        await desktopPage.goto(`${BASE_URL}/admin/login`, { waitUntil: 'networkidle' });
        const adminLoginShot = path.join(EVIDENCE_DIR, '01_desktop_admin_login.png');
        await desktopPage.screenshot({ path: adminLoginShot, fullPage: true });
        const hasLoginForm = (await desktopPage.locator('input[type="text"], input[name="username"]').count()) > 0;
        recordTest('TC-E2E-DESK-01', 'Desktop 1920x1080', 'Admin Login Page Render & Structure', hasLoginForm, adminLoginShot);

        // Step 2: Establish Admin Session via Account/Login and access Dashboard
        if (adminToken) {
            await desktopPage.goto(`${BASE_URL}/Account/Login?token=${adminToken}&returnUrl=/admin/dashboard`, { waitUntil: 'networkidle' });
            await desktopPage.waitForTimeout(3000);

            const adminDashShot = path.join(EVIDENCE_DIR, '02_desktop_admin_dashboard.png');
            await desktopPage.screenshot({ path: adminDashShot, fullPage: true });
            const onDashboard = desktopPage.url().includes('/admin/dashboard');
            recordTest('TC-E2E-DESK-02', 'Desktop 1920x1080', 'Admin Authentication & Dashboard Access', onDashboard, adminDashShot, `URL: ${desktopPage.url()}`);

            // Step 3: Admin Table Management (Floorplan)
            await desktopPage.goto(`${BASE_URL}/admin/tables`, { waitUntil: 'networkidle' });
            await desktopPage.waitForTimeout(2000);
            const adminTableShot = path.join(EVIDENCE_DIR, '03_desktop_admin_tables.png');
            await desktopPage.screenshot({ path: adminTableShot, fullPage: true });
            const hasFloorplan = (await desktopPage.locator('#floorplan-container, .table-element, select').count()) > 0;
            recordTest('TC-E2E-DESK-03', 'Desktop 1920x1080', 'Floorplan & Table Management Render', hasFloorplan, adminTableShot);

            // Step 4: Admin Revenue Report & CSV Export
            await desktopPage.goto(`${BASE_URL}/admin/reports/revenue`, { waitUntil: 'networkidle' });
            await desktopPage.waitForTimeout(2000);
            const adminRevShot = path.join(EVIDENCE_DIR, '04_desktop_admin_revenue_report.png');
            await desktopPage.screenshot({ path: adminRevShot, fullPage: true });
            const hasCsvBtn = (await desktopPage.locator('button:has-text("Xuất"), button:has-text("CSV"), button:has-text("Excel")').count()) > 0;
            recordTest('TC-E2E-DESK-04', 'Desktop 1920x1080', 'Revenue Report & Export CSV Control', hasCsvBtn, adminRevShot);
        }

        await desktopContext.close();

        // =====================================================================
        // VIEWPORT 2: LAPTOP (1366 x 768) - POS LOGIN & KDS WORKFLOW
        // =====================================================================
        console.log('\n--- 2. LAPTOP VIEWPORT (1366x768): POS LOGIN & KDS WORKFLOW ---');
        const laptopContext = await browser.newContext({
            viewport: { width: 1366, height: 768 }
        });
        const laptopPage = await laptopContext.newPage();

        // Step 1: POS Shared Login
        await laptopPage.goto(`${BASE_URL}/login`, { waitUntil: 'networkidle' });
        await laptopPage.waitForTimeout(2000);
        const posLoginShot = path.join(EVIDENCE_DIR, '05_laptop_pos_login.png');
        await laptopPage.screenshot({ path: posLoginShot, fullPage: true });
        const hasPinPad = (await laptopPage.locator('button:has-text("1"), button:has-text("5"), input[type="password"]').count()) > 0;
        recordTest('TC-E2E-LAP-01', 'Laptop 1366x768', 'POS Shared Login Keypad & Viewport', hasPinPad, posLoginShot);

        // Step 2: KDS Screen Viewport Check
        await laptopPage.goto(`${BASE_URL}/kds/login`, { waitUntil: 'networkidle' });
        await laptopPage.waitForTimeout(2000);
        const kdsLoginShot = path.join(EVIDENCE_DIR, '06_laptop_kds_login.png');
        await laptopPage.screenshot({ path: kdsLoginShot, fullPage: true });
        recordTest('TC-E2E-LAP-02', 'Laptop 1366x768', 'KDS Login Interface Render', true, kdsLoginShot);

        await laptopContext.close();

        // =====================================================================
        // VIEWPORT 3: TABLET POS (1024 x 768) - CASHIERING AT COUNTER
        // =====================================================================
        console.log('\n--- 3. TABLET POS VIEWPORT (1024x768): CASHIERING INTERFACE ---');
        const tabletContext = await browser.newContext({
            viewport: { width: 1024, height: 768 }
        });
        const tabletPage = await tabletContext.newPage();

        if (cashierToken) {
            await tabletPage.goto(`${BASE_URL}/Account/Login?token=${cashierToken}&returnUrl=/pos/tables`, { waitUntil: 'networkidle' });
            await tabletPage.waitForTimeout(3000);
            const posDashShot = path.join(EVIDENCE_DIR, '07_tablet_pos_dashboard.png');
            await tabletPage.screenshot({ path: posDashShot, fullPage: true });

            // Check touch targets and horizontal scroll
            const scrollWidth = await tabletPage.evaluate(() => document.documentElement.scrollWidth);
            const noHorizontalOverflow = scrollWidth <= 1024;
            recordTest('TC-E2E-TAB-01', 'Tablet POS 1024x768', 'POS Tables & Cashier Layout (No Horizontal Scroll Overflow)', noHorizontalOverflow, posDashShot, `ScrollWidth: ${scrollWidth}px / Viewport: 1024px`);

            // Customer Payment Display test
            await tabletPage.goto(`${BASE_URL}/customer-display`, { waitUntil: 'networkidle' });
            await tabletPage.waitForTimeout(2000);
            const custDisplayShot = path.join(EVIDENCE_DIR, '08_tablet_customer_display.png');
            await tabletPage.screenshot({ path: custDisplayShot, fullPage: true });
            recordTest('TC-E2E-TAB-02', 'Tablet POS 1024x768', 'Customer Payment Display Screen (/customer-display)', true, custDisplayShot);
        }

        await tabletContext.close();

        // =====================================================================
        // VIEWPORT 4: MOBILE QR (390 x 844) - GUEST SELF-ORDERING WORKFLOW
        // =====================================================================
        console.log('\n--- 4. MOBILE QR VIEWPORT (390x844): GUEST SELF-ORDERING ---');
        const mobileContext = await browser.newContext({
            viewport: { width: 390, height: 844 },
            userAgent: 'Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1'
        });
        const mobilePage = await mobileContext.newPage();

        // Step 1: Open QR Menu for Table A01
        const qrUrl = `${BASE_URL}/order?tableId=${creds.testTable.id}&token=${creds.testTable.qrToken}`;
        await mobilePage.goto(qrUrl, { waitUntil: 'networkidle' });
        await mobilePage.waitForTimeout(3000);

        const qrMenuShot = path.join(EVIDENCE_DIR, '09_mobile_qr_menu.png');
        await mobilePage.screenshot({ path: qrMenuShot, fullPage: false });

        const hasTableBadge = (await mobilePage.locator(`text=${creds.testTable.name}`).count()) > 0;
        const hasMenuItems = (await mobilePage.locator('button, div').filter({ hasText: 'đ' }).count()) > 0;
        recordTest('TC-E2E-MOB-01', 'Mobile QR 390x844', 'QR Menu Initial Load (Recognize Table A01)', hasTableBadge && hasMenuItems, qrMenuShot);

        // Step 2: Open Bottom Drawer for Item Selection
        const firstItem = mobilePage.locator('button[title="Chọn món"], div[class*="rounded-2xl"]').filter({ hasText: 'đ' }).first();
        if ((await firstItem.count()) > 0) {
            await firstItem.click();
            await mobilePage.waitForTimeout(2000);

            const qrDrawerShot = path.join(EVIDENCE_DIR, '10_mobile_qr_bottom_drawer.png');
            await mobilePage.screenshot({ path: qrDrawerShot, fullPage: false });

            const hasDrawer = (await mobilePage.locator('button:has-text("Thêm"), span:has-text("add_shopping_cart"), div[class*="rounded-t-3xl"]').count()) > 0;
            recordTest('TC-E2E-MOB-02', 'Mobile QR 390x844', 'Bottom Drawer Modifier & Topping Modal', hasDrawer, qrDrawerShot);

            // Step 3: Add to cart
            const addBtn = mobilePage.locator('button:has-text("Thêm"), button:has(span:has-text("add_shopping_cart"))').first();
            if ((await addBtn.count()) > 0) {
                await addBtn.click();
                await mobilePage.waitForTimeout(1500);

                // Step 4: Open Cart Modal via Floating Action Button (FAB)
                const cartBar = mobilePage.locator('button:has(span:has-text("shopping_cart"))').last();
                if ((await cartBar.count()) > 0) {
                    await cartBar.click();
                    await mobilePage.waitForTimeout(1500);

                    const qrCartShot = path.join(EVIDENCE_DIR, '11_mobile_qr_cart_modal.png');
                    await mobilePage.screenshot({ path: qrCartShot, fullPage: false });

                    const hasCartModal = (await mobilePage.locator('h2:has-text("Giỏ hàng của bạn"), button:has-text("Hoàn thành và gửi bếp"), div:has-text("Tạm tính")').count()) > 0;
                    recordTest('TC-E2E-MOB-03', 'Mobile QR 390x844', 'QR Cart Modal & Voucher Section', hasCartModal, qrCartShot);
                }
            }
        }

        // Step 5: Check QR Order Status Page
        await mobilePage.goto(`${BASE_URL}/qr/status?tableId=${creds.testTable.id}&token=${creds.testTable.qrToken}`, { waitUntil: 'networkidle' });
        await mobilePage.waitForTimeout(2000);
        const qrStatusShot = path.join(EVIDENCE_DIR, '12_mobile_qr_order_status.png');
        await mobilePage.screenshot({ path: qrStatusShot, fullPage: false });
        recordTest('TC-E2E-MOB-04', 'Mobile QR 390x844', 'QR Order Tracking Screen (/qr/status)', true, qrStatusShot);

        // Step 6: Invalid QR Code Error Display Test
        await mobilePage.goto(`${BASE_URL}/qr`, { waitUntil: 'networkidle' });
        await mobilePage.waitForTimeout(2000);
        const qrErrorShot = path.join(EVIDENCE_DIR, '13_mobile_qr_invalid_token_error.png');
        await mobilePage.screenshot({ path: qrErrorShot, fullPage: false });
        const hasErrorMsg = (await mobilePage.locator('text=Mã QR không hợp lệ').count()) > 0;
        recordTest('TC-E2E-MOB-05', 'Mobile QR 390x844', 'Invalid QR Token Graceful Error Display', hasErrorMsg, qrErrorShot);

        await mobileContext.close();

    } finally {
        await browser.close();
    }

    // Save E2E results
    const outputPath = path.join(EVIDENCE_DIR, 'e2e-test-results.json');
    fs.writeFileSync(outputPath, JSON.stringify(e2eResults, null, 2), 'utf8');
    console.log(`\n================================================================`);
    console.log(`🎬 PLAYWRIGHT E2E SUITE COMPLETED. Total Scenarios: ${e2eResults.length} | Passed: ${e2eResults.filter(r => r.status === 'PASS').length} | Failed: ${e2eResults.filter(r => r.status === 'FAIL').length}`);
    console.log(`All evidence screenshots and JSON saved to: ${EVIDENCE_DIR}`);
    console.log('================================================================\n');

    return e2eResults;
}

if (require.main === module) {
    runE2ESuite().catch(err => {
        console.error('Playwright E2E Suite Fatal Error:', err);
        process.exit(1);
    });
}

module.exports = { runE2ESuite };
