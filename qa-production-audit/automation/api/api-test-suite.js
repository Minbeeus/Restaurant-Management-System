/**
 * Pizza Corner RMS - Production API & Contract Automated Test Suite
 * Target: https://pizzacorner.cloud
 * Compliant with Production Safety Rules (Prefix [QA_TEST] & 100% Cleanup)
 */

const fs = require('fs');
const path = require('path');

const creds = JSON.parse(fs.readFileSync(path.join(__dirname, '../test-data/test-credentials.json'), 'utf8'));
const BASE_URL = creds.baseUrl;

const results = [];
let adminToken = '';
let managerToken = '';
let cashierToken = '';
let chefToken = '';

async function request(endpoint, options = {}) {
    const url = endpoint.startsWith('http') ? endpoint : `${BASE_URL}${endpoint}`;
    const start = performance.now();
    const headers = {
        'Content-Type': 'application/json',
        'Accept': 'application/json',
        ...(options.headers || {})
    };

    try {
        const fetchOptions = {
            method: options.method || 'GET',
            headers,
        };
        if (options.body) {
            fetchOptions.body = typeof options.body === 'string' ? options.body : JSON.stringify(options.body);
        }

        const res = await fetch(url, fetchOptions);
        const duration = Math.round(performance.now() - start);
        let data = null;
        const text = await res.text();
        try {
            data = JSON.parse(text);
        } catch {
            data = text;
        }

        return {
            status: res.status,
            ok: res.ok,
            duration,
            headers: Object.fromEntries(res.headers.entries()),
            data,
            rawText: text
        };
    } catch (err) {
        const duration = Math.round(performance.now() - start);
        return {
            status: 0,
            ok: false,
            duration,
            error: err.message,
            headers: {},
            data: null,
            rawText: ''
        };
    }
}

function logTest(tcId, group, name, expected, actual, pass, duration, notes = '') {
    const item = {
        tcId,
        group,
        name,
        expected,
        actual,
        pass,
        duration: `${duration}ms`,
        status: pass ? 'PASS' : 'FAIL',
        notes: duration > 1500 ? `[LATENCY WARNING: ${duration}ms > 1500ms] ${notes}` : notes
    };
    results.push(item);
    const icon = pass ? '✅' : '❌';
    console.log(`${icon} [${tcId}] ${group} - ${name} | ${item.status} (${duration}ms)`);
    if (!pass) {
        console.log(`   Expected: ${expected} | Actual: ${actual}`);
    }
    if (duration > 1500) {
        console.warn(`   ⚠️ Warning: High Latency (${duration}ms > 1500ms)`);
    }
}

async function runTestSuite() {
    console.log('================================================================');
    console.log(`🚀 STARTING PRODUCTION API TEST SUITE: ${BASE_URL}`);
    console.log(`Time: ${new Date().toISOString()}`);
    console.log('================================================================\n');

    // ---------------------------------------------------------
    // GROUP 1: AUTHENTICATION & RBAC APIs
    // ---------------------------------------------------------
    console.log('\n--- GROUP 1: AUTHENTICATION & RBAC APIs ---');

    // TC-API-AUTH-01: Admin login valid
    let res = await request('/api/v1/auth/login', {
        method: 'POST',
        body: { username: creds.admin.username, password: creds.admin.password }
    });
    const adminPass = res.status === 200 && res.data?.success === true && !!res.data?.data?.token;
    if (adminPass) adminToken = res.data.data.token;
    logTest('TC-API-AUTH-01', 'Auth & RBAC', 'Admin Password Login (Valid)', '200 OK + JWT', `${res.status} + Token:${!!adminToken}`, adminPass, res.duration);

    // TC-API-AUTH-02: Admin login invalid password
    res = await request('/api/v1/auth/login', {
        method: 'POST',
        body: { username: creds.admin.username, password: 'WrongPassword_123!' }
    });
    logTest('TC-API-AUTH-02', 'Auth & RBAC', 'Admin Login with Wrong Password', '401 Unauthorized', `${res.status}`, res.status === 401, res.duration);

    // TC-API-AUTH-03: Manager PIN login
    res = await request('/api/v1/auth/pin-login', {
        method: 'POST',
        body: { pinCode: creds.posManager.pinCode }
    });
    const mgrPass = res.status === 200 && res.data?.data?.roleName === 'Manager';
    if (mgrPass) managerToken = res.data.data.token;
    logTest('TC-API-AUTH-03', 'Auth & RBAC', 'Manager PIN Login (026478)', '200 OK + Role Manager', `${res.status} + Role:${res.data?.data?.roleName}`, mgrPass, res.duration);

    // TC-API-AUTH-04: Cashier PIN login
    res = await request('/api/v1/auth/pin-login', {
        method: 'POST',
        body: { pinCode: creds.posStaff.pinCode }
    });
    const cashPass = res.status === 200 && res.data?.data?.roleName === 'Cashier';
    if (cashPass) cashierToken = res.data.data.token;
    logTest('TC-API-AUTH-04', 'Auth & RBAC', 'Cashier PIN Login (002007)', '200 OK + Role Cashier', `${res.status} + Role:${res.data?.data?.roleName}`, cashPass, res.duration);

    // TC-API-AUTH-05: Chef PIN login
    res = await request('/api/v1/auth/pin-login', {
        method: 'POST',
        body: { pinCode: creds.kdsChef.pinCode }
    });
    const chefPass = res.status === 200 && res.data?.data?.roleName === 'Chef';
    if (chefPass) chefToken = res.data.data.token;
    logTest('TC-API-AUTH-05', 'Auth & RBAC', 'Chef PIN Login (147852)', '200 OK + Role Chef', `${res.status} + Role:${res.data?.data?.roleName}`, chefPass, res.duration);

    // TC-API-AUTH-06: Invalid PIN
    res = await request('/api/v1/auth/pin-login', {
        method: 'POST',
        body: { pinCode: '999999' }
    });
    logTest('TC-API-AUTH-06', 'Auth & RBAC', 'Invalid PIN Login (999999)', '401 Unauthorized', `${res.status}`, res.status === 401, res.duration);

    // TC-API-AUTH-07: Verify Manager PIN endpoint
    res = await request('/api/v1/auth/verify-manager-pin', {
        method: 'POST',
        body: { pinCode: creds.posManager.pinCode }
    });
    logTest('TC-API-AUTH-07', 'Auth & RBAC', 'Verify Manager PIN API', '200 OK + isValid: true', `${res.status} + isValid:${res.data?.data?.isValid}`, res.status === 200 && res.data?.data?.isValid === true, res.duration);

    // TC-API-AUTH-08: Get Current User (Me) with Admin Token
    res = await request('/api/v1/auth/me', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-AUTH-08', 'Auth & RBAC', 'Get Current User (/api/v1/auth/me)', '200 OK + User details', `${res.status} + username:${res.data?.data?.username}`, res.status === 200 && res.data?.data?.username === 'admin', res.duration);

    // TC-API-AUTH-09: Get Current User without Token
    res = await request('/api/v1/auth/me');
    logTest('TC-API-AUTH-09', 'Auth & RBAC', 'Unauthenticated Me Endpoint Call', '401 Unauthorized', `${res.status}`, res.status === 401, res.duration);

    // TC-API-AUTH-10: RBAC Crossing - Cashier calling Admin Only Test
    res = await request('/api/v1/auth/admin-only-test', {
        headers: { 'Authorization': `Bearer ${cashierToken}` }
    });
    logTest('TC-API-AUTH-10', 'Auth & RBAC', 'RBAC Enforcement: Cashier calling AdminOnlyTest', '403 Forbidden', `${res.status}`, res.status === 403, res.duration);

    // ---------------------------------------------------------
    // GROUP 2: ADMIN BOH APIs
    // ---------------------------------------------------------
    console.log('\n--- GROUP 2: ADMIN BOH APIs ---');

    // TC-API-ADM-01: Dashboard Summary
    res = await request('/api/v1/dashboard/summary', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-01', 'Admin Site', 'Get Dashboard Summary', '200 OK with metrics', `${res.status}`, res.status === 200 && res.data !== null, res.duration);

    // TC-API-ADM-02: Dashboard Sales Chart
    res = await request('/api/v1/dashboard/sales-chart', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-02', 'Admin Site', 'Get Sales Chart Data', '200 OK with array points', `${res.status}`, res.status === 200 && Array.isArray(res.data), res.duration);

    // TC-API-ADM-03: Dashboard Top Movers
    res = await request('/api/v1/dashboard/top-movers', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-03', 'Admin Site', 'Get Top Movers List', '200 OK with items', `${res.status}`, res.status === 200 && Array.isArray(res.data), res.duration);

    // TC-API-ADM-04: Dashboard Activity Feed
    res = await request('/api/v1/dashboard/activity-feed', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-04', 'Admin Site', 'Get Activity Feed', '200 OK with feed items', `${res.status}`, res.status === 200 && Array.isArray(res.data), res.duration);

    // TC-API-ADM-05: Get Tables List
    res = await request('/api/v1/tables', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-05', 'Admin Site', 'Get All Tables Floorplan', '200 OK with tables', `${res.status} + count:${Array.isArray(res.data) ? res.data.length : 0}`, res.status === 200 && Array.isArray(res.data) && res.data.length > 0, res.duration);

    // TC-API-ADM-06: Get Areas List
    res = await request('/api/v1/areas', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-06', 'Admin Site', 'Get Areas List', '200 OK with areas', `${res.status} + count:${Array.isArray(res.data) ? res.data.length : 0}`, res.status === 200 && Array.isArray(res.data), res.duration);

    // TC-API-ADM-07: Get Categories List
    res = await request('/api/v1/categories', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-07', 'Admin Site', 'Get Categories List', '200 OK with categories', `${res.status}`, res.status === 200, res.duration);

    // TC-API-ADM-08: Get Menu Items List
    res = await request('/api/v1/menu-items', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-08', 'Admin Site', 'Get Menu Items List', '200 OK with items', `${res.status}`, res.status === 200, res.duration);

    // TC-API-ADM-09: Get Revenue Report
    res = await request('/api/v1/reports/revenue', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-09', 'Admin Site', 'Get Revenue Report', '200 OK with revenue data', `${res.status}`, res.status === 200 && res.data?.success === true, res.duration);

    // TC-API-ADM-10: Get Top Movers Report
    res = await request('/api/v1/reports/top-movers', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-10', 'Admin Site', 'Get Top Movers Report', '200 OK with data', `${res.status}`, res.status === 200 && res.data?.success === true, res.duration);

    // TC-API-ADM-11: Get System Settings
    res = await request('/api/v1/system/settings', {
        headers: { 'Authorization': `Bearer ${adminToken}` }
    });
    logTest('TC-API-ADM-11', 'Admin Site', 'Get System Settings', '200 OK with persistent settings', `${res.status}`, res.status === 200, res.duration);

    // TC-API-ADM-12: Lifecycle Test: Create [QA_TEST] Table -> Update -> Delete (Cleanup)
    console.log('   Testing [QA_TEST] Table Lifecycle on Production...');
    let createdTableId = null;
    res = await request('/api/v1/tables', {
        method: 'POST',
        headers: { 'Authorization': `Bearer ${adminToken}` },
        body: {
            name: '[QA_TEST] Bàn Audit 99',
            capacity: 4,
            areaId: 1002,
            sortOrder: 99
        }
    });
    if ((res.status === 200 || res.status === 201) && res.data?.id) {
        createdTableId = res.data.id;
        logTest('TC-API-ADM-12a', 'Admin Site', 'Create [QA_TEST] Table', '200/201 Created', `${res.status} ID:${createdTableId}`, true, res.duration);

        // Update table details
        let updateRes = await request(`/api/v1/tables/${createdTableId}`, {
            method: 'PUT',
            headers: { 'Authorization': `Bearer ${adminToken}` },
            body: {
                name: '[QA_TEST] Bàn Audit 99 Đã Cập Nhật',
                capacity: 6,
                areaId: 1002,
                sortOrder: 99,
                isActive: true,
                status: 0
            }
        });
        logTest('TC-API-ADM-12b', 'Admin Site', 'Update [QA_TEST] Table', '200 OK', `${updateRes.status}`, updateRes.status === 200, updateRes.duration);

        // Cleanup: Delete table
        let delRes = await request(`/api/v1/tables/${createdTableId}`, {
            method: 'DELETE',
            headers: { 'Authorization': `Bearer ${adminToken}` }
        });
        logTest('TC-API-ADM-12c', 'Admin Site', 'CLEANUP: Delete [QA_TEST] Table', '200/204 Deleted', `${delRes.status}`, delRes.status === 200 || delRes.status === 204, delRes.duration, 'Production Cleanup Verified');
    } else {
        logTest('TC-API-ADM-12', 'Admin Site', 'Create [QA_TEST] Table Lifecycle', '200/201 Created', `${res.status} Response:${JSON.stringify(res.data)}`, false, res.duration);
    }

    // ---------------------------------------------------------
    // GROUP 3: POS CASHIERING APIs
    // ---------------------------------------------------------
    console.log('\n--- GROUP 3: POS CASHIERING APIs ---');

    // TC-API-POS-01: Tables overview for POS
    res = await request('/api/v1/pos/tables/overview', {
        headers: { 'Authorization': `Bearer ${cashierToken}` }
    });
    logTest('TC-API-POS-01', 'POS Site', 'Get POS Tables Overview', '200 OK with table states', `${res.status}`, res.status === 200, res.duration);

    // TC-API-POS-02: Takeaway orders list
    res = await request('/api/v1/pos/takeaway/orders', {
        headers: { 'Authorization': `Bearer ${cashierToken}` }
    });
    logTest('TC-API-POS-02', 'POS Site', 'Get Takeaway Orders List', '200 OK', `${res.status}`, res.status === 200, res.duration);

    // TC-API-POS-03: Shifts - Check active shift
    res = await request('/api/v1/shifts/has-active', {
        headers: { 'Authorization': `Bearer ${cashierToken}` }
    });
    logTest('TC-API-POS-03', 'POS Site', 'Check Active Shift Status', '200 OK', `${res.status}`, res.status === 200, res.duration);

    // TC-API-POS-04: Generate VietQR endpoint check
    res = await request('/api/v1/payments/generate-vietqr', {
        method: 'POST',
        body: { orderId: 1002, amount: 149000, orderCode: 'ORD-TEST-01' }
    });
    logTest('TC-API-POS-04', 'POS Site', 'Generate Dynamic VietQR API', '200 OK or 400 with valid structure', `${res.status}`, res.status === 200 || res.status === 400, res.duration);

    // ---------------------------------------------------------
    // GROUP 4: KITCHEN DISPLAY SYSTEM (KDS) APIs
    // ---------------------------------------------------------
    console.log('\n--- GROUP 4: KITCHEN DISPLAY SYSTEM (KDS) APIs ---');

    // TC-API-KDS-01: Get Active Tickets
    res = await request('/api/v1/kds/tickets/active', {
        headers: { 'Authorization': `Bearer ${chefToken}` }
    });
    logTest('TC-API-KDS-01', 'KDS', 'Get Active Kitchen Tickets', '200 OK with tickets', `${res.status}`, res.status === 200, res.duration);

    // TC-API-KDS-02: Toggle Sold Out authorization check (Unauthorized without token)
    res = await request('/api/v1/kds/items/1073/sold-out', {
        method: 'POST'
    });
    logTest('TC-API-KDS-02', 'KDS', 'Toggle Sold Out without Auth', '401 Unauthorized', `${res.status}`, res.status === 401, res.duration);

    // ---------------------------------------------------------
    // GROUP 5: QR ORDERING APIs (Anonymous)
    // ---------------------------------------------------------
    console.log('\n--- GROUP 5: QR ORDERING APIs ---');

    // TC-API-QR-01: Get QR Menu with valid table and token
    res = await request(`/api/v1/qr/menu?tableId=${creds.testTable.id}&token=${creds.testTable.qrToken}`);
    const qrMenuPass = res.status === 200 && res.data?.success === true && res.data?.data?.tableName === creds.testTable.name;
    logTest('TC-API-QR-01', 'QR Ordering', 'Get Public QR Menu (Valid Table & Token)', '200 OK + Menu items', `${res.status} + Table:${res.data?.data?.tableName}`, qrMenuPass, res.duration);

    // TC-API-QR-02: Get QR Menu with invalid token
    res = await request(`/api/v1/qr/menu?tableId=${creds.testTable.id}&token=INVALID_TOKEN_TEST_XYZ`);
    logTest('TC-API-QR-02', 'QR Ordering', 'Get Public QR Menu with Invalid Token', '400/401/404 Rejected', `${res.status}`, res.status >= 400, res.duration);

    // TC-API-QR-03: Get Item Detail with Modifiers
    res = await request(`/api/v1/qr/menu-items/1073?tableId=${creds.testTable.id}&token=${creds.testTable.qrToken}`);
    logTest('TC-API-QR-03', 'QR Ordering', 'Get Menu Item Detail & Modifiers', '200 OK', `${res.status}`, res.status === 200, res.duration);

    // ---------------------------------------------------------
    // GROUP 6: PERFORMANCE & CONTRACT INTEGRITY
    // ---------------------------------------------------------
    console.log('\n--- GROUP 6: PERFORMANCE & ERROR MASKING ---');

    // TC-API-NFR-01: Error masking test - Malformed JSON
    res = await request('/api/v1/auth/login', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: '{"username": "admin", invalid_json'
    });
    const noStackTrace = !res.rawText.includes('System.Exception') && !res.rawText.includes('Microsoft.AspNetCore') && !res.rawText.includes('SqlException');
    logTest('TC-API-NFR-01', 'Non-Functional', 'Error Masking (Malformed JSON, No StackTrace)', '400 Bad Request & No StackTrace', `${res.status} (StackTrace Clean: ${noStackTrace})`, res.status === 400 && noStackTrace, res.duration);

    // TC-API-NFR-02: Endpoint Non-Existent (404 Contract)
    res = await request('/api/v1/non-existent-endpoint-test-12345');
    logTest('TC-API-NFR-02', 'Non-Functional', 'Non-existent Endpoint 404 Contract', '404 Not Found', `${res.status}`, res.status === 404, res.duration);

    // Save results to file
    const outputPath = path.join(__dirname, '../../evidence/api-test-results.json');
    fs.writeFileSync(outputPath, JSON.stringify(results, null, 2), 'utf8');
    console.log(`\n================================================================`);
    console.log(`📊 API TEST EXECUTION COMPLETE. Total: ${results.length} | Passed: ${results.filter(r => r.pass).length} | Failed: ${results.filter(r => !r.pass).length}`);
    console.log(`Saved detailed JSON report to: ${outputPath}`);
    console.log('================================================================\n');

    return results;
}

if (require.main === module) {
    runTestSuite().catch(err => {
        console.error('API Test Suite Fatal Error:', err);
        process.exit(1);
    });
}

module.exports = { runTestSuite };
