/**
 * Pizza Corner RMS - Production Non-Destructive Security Audit Suite
 * Target: https://pizzacorner.cloud
 * Tests OWASP Top 10 web vulnerabilities safely without disruption or data alteration.
 */

const fs = require('fs');
const path = require('path');

const creds = JSON.parse(fs.readFileSync(path.join(__dirname, '../test-data/test-credentials.json'), 'utf8'));
const BASE_URL = creds.baseUrl;

const securityFindings = [];
let adminToken = '';
let cashierToken = '';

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
            redirect: 'manual' // Inspect 301/302 redirects without auto-following
        };
        if (options.body) {
            fetchOptions.body = typeof options.body === 'string' ? options.body : JSON.stringify(options.body);
        }

        const res = await fetch(url, fetchOptions);
        const duration = Math.round(performance.now() - start);
        const text = await res.text();
        let data = null;
        try {
            data = JSON.parse(text);
        } catch {
            data = text;
        }

        // Collect all set-cookie headers
        const setCookies = [];
        if (res.headers.getSetCookie) {
            setCookies.push(...res.headers.getSetCookie());
        } else if (res.headers.get('set-cookie')) {
            setCookies.push(res.headers.get('set-cookie'));
        }

        return {
            status: res.status,
            ok: res.ok,
            duration,
            headers: Object.fromEntries(res.headers.entries()),
            setCookies,
            data,
            rawText: text
        };
    } catch (err) {
        return {
            status: 0,
            ok: false,
            duration: 0,
            error: err.message,
            headers: {},
            setCookies: [],
            data: null,
            rawText: ''
        };
    }
}

function logSecurityCheck(id, category, testName, riskLevel, passed, evidence, remediation = '') {
    const finding = {
        id,
        category,
        testName,
        riskLevel,
        status: passed ? 'PASS' : (riskLevel === 'Info' ? 'INFO' : 'FAIL'),
        passed,
        evidence,
        remediation
    };
    securityFindings.push(finding);
    const icon = passed ? '🛡️ [PASS]' : (riskLevel === 'Critical' ? '🚨 [CRITICAL]' : (riskLevel === 'Major' ? '⚠️ [MAJOR]' : 'ℹ️ [INFO/MINOR]'));
    console.log(`${icon} [${id}] ${category}: ${testName} -> ${finding.status}`);
    if (!passed) {
        console.log(`   Evidence: ${JSON.stringify(evidence)}`);
        if (remediation) console.log(`   Recommendation: ${remediation}`);
    }
}

async function runSecuritySuite() {
    console.log('================================================================');
    console.log(`🔒 RUNNING PRODUCTION SECURITY AUDIT (OWASP TOP 10 NON-DESTRUCTIVE)`);
    console.log(`Target: ${BASE_URL}`);
    console.log(`Time: ${new Date().toISOString()}`);
    console.log('================================================================\n');

    // Step 0: Obtain valid tokens for RBAC testing
    const adminLoginRes = await request('/api/v1/auth/login', {
        method: 'POST',
        body: { username: creds.admin.username, password: creds.admin.password }
    });
    if (adminLoginRes.status === 200 && adminLoginRes.data?.data?.token) {
        adminToken = adminLoginRes.data.data.token;
    }

    const cashierLoginRes = await request('/api/v1/auth/pin-login', {
        method: 'POST',
        body: { pinCode: creds.posStaff.pinCode }
    });
    if (cashierLoginRes.status === 200 && cashierLoginRes.data?.data?.token) {
        cashierToken = cashierLoginRes.data.data.token;
    }

    // ---------------------------------------------------------
    // 1. BROKEN ACCESS CONTROL & RBAC
    // ---------------------------------------------------------
    console.log('\n--- 1. BROKEN ACCESS CONTROL & RBAC ---');

    // SEC-01: Anonymous Access to Admin Endpoints
    const endpointsToProtect = [
        '/api/v1/dashboard/summary',
        '/api/v1/tables',
        '/api/v1/system/settings',
        '/api/v1/reports/revenue',
        '/api/v1/auth/admin-only-test'
    ];
    for (const ep of endpointsToProtect) {
        const res = await request(ep);
        const pass = res.status === 401;
        logSecurityCheck(`SEC-BAC-01-${ep.split('/').pop()}`, 'Broken Access Control', `Anonymous Call to ${ep}`, 'Critical', pass,
            { status: res.status, expected: 401 },
            'Ensure [Authorize] is enforced on all sensitive administrative endpoints.'
        );
    }

    // SEC-02: Privilege Escalation / Cross-Role Access (Cashier calling Admin-only API)
    const cashierAdminTestRes = await request('/api/v1/auth/admin-only-test', {
        headers: { 'Authorization': `Bearer ${cashierToken}` }
    });
    logSecurityCheck('SEC-BAC-02', 'Broken Access Control', 'Cashier Role calling Admin-only Endpoint', 'Critical',
        cashierAdminTestRes.status === 403,
        { status: cashierAdminTestRes.status, expected: 403 },
        'Ensure [Authorize(Roles = "Admin")] strictly rejects non-admin roles with 403 Forbidden.'
    );

    // ---------------------------------------------------------
    // 2. COOKIE SECURITY FLAGS AUDIT
    // ---------------------------------------------------------
    console.log('\n--- 2. COOKIE SECURITY FLAGS AUDIT ---');

    // Request Account/Login with token to inspect generated auth cookie
    let cookieRes = await request(`/Account/Login?token=${adminToken}&returnUrl=/admin/dashboard`);
    const cookies = cookieRes.setCookies;

    let restaurantAuthCookie = cookies.find(c => c.includes('RestaurantAuth='));
    let antiforgeryCookie = cookies.find(c => c.includes('Antiforgery'));

    // If not found in redirect, check root page
    if (!antiforgeryCookie) {
        const rootRes = await request('/');
        antiforgeryCookie = rootRes.setCookies.find(c => c.includes('Antiforgery'));
    }

    // SEC-CK-01: RestaurantAuth HttpOnly Flag
    const isHttpOnly = restaurantAuthCookie ? /httponly/i.test(restaurantAuthCookie) : false;
    logSecurityCheck('SEC-CK-01', 'Cookie Security', 'RestaurantAuth Cookie HttpOnly Flag', 'Major',
        isHttpOnly,
        { cookie: restaurantAuthCookie ? 'Present' : 'Not Found', httpOnly: isHttpOnly },
        'Always set HttpOnly = true to prevent XSS attacks from reading auth session cookies.'
    );

    // SEC-CK-02: RestaurantAuth Secure Flag (CRITICAL finding if missing on HTTPS!)
    const isSecure = restaurantAuthCookie ? /secure/i.test(restaurantAuthCookie) : false;
    logSecurityCheck('SEC-CK-02', 'Cookie Security', 'RestaurantAuth Cookie Secure Flag on HTTPS', 'Major',
        isSecure,
        { cookieRaw: restaurantAuthCookie, secureFlagPresent: isSecure },
        'Add Cookie.SecurePolicy = CookieSecurePolicy.Always in Program.cs and configure ForwardedHeadersOptions to detect HTTPS behind reverse proxy.'
    );

    // SEC-CK-03: RestaurantAuth SameSite Flag
    const isSameSite = restaurantAuthCookie ? /samesite=(lax|strict)/i.test(restaurantAuthCookie) : false;
    logSecurityCheck('SEC-CK-03', 'Cookie Security', 'RestaurantAuth Cookie SameSite Flag', 'Minor',
        isSameSite,
        { cookieRaw: restaurantAuthCookie, sameSitePresent: isSameSite },
        'Set SameSite=Lax or Strict to mitigate CSRF attacks.'
    );

    // ---------------------------------------------------------
    // 3. HTTP SECURITY HEADERS AUDIT
    // ---------------------------------------------------------
    console.log('\n--- 3. HTTP SECURITY HEADERS AUDIT ---');

    const headersRes = await request('/admin/login');
    const headers = headersRes.headers;

    // SEC-HDR-01: Content-Security-Policy
    const hasCsp = !!headers['content-security-policy'];
    logSecurityCheck('SEC-HDR-01', 'Security Headers', 'Content-Security-Policy (CSP) Header', 'Major',
        hasCsp,
        { header: headers['content-security-policy'] || 'Missing' },
        'Configure a robust Content-Security-Policy to restrict script sources and object embeds.'
    );

    // SEC-HDR-02: X-Frame-Options (Clickjacking Protection)
    const xFrame = headers['x-frame-options'];
    const hasXFrame = !!xFrame && (xFrame.toUpperCase() === 'DENY' || xFrame.toUpperCase() === 'SAMEORIGIN');
    logSecurityCheck('SEC-HDR-02', 'Security Headers', 'X-Frame-Options Header', 'Major',
        hasXFrame,
        { header: xFrame || 'Missing' },
        'Set X-Frame-Options: SAMEORIGIN or DENY to prevent clickjacking in iframes.'
    );

    // SEC-HDR-03: Strict-Transport-Security (HSTS)
    const hsts = headers['strict-transport-security'];
    logSecurityCheck('SEC-HDR-03', 'Security Headers', 'Strict-Transport-Security (HSTS) Header', 'Major',
        !!hsts,
        { header: hsts || 'Missing' },
        'Add Strict-Transport-Security: max-age=31536000; includeSubDomains to force HTTPS connection.'
    );

    // SEC-HDR-04: X-Content-Type-Options
    const xContentType = headers['x-content-type-options'];
    logSecurityCheck('SEC-HDR-04', 'Security Headers', 'X-Content-Type-Options Header', 'Minor',
        !!xContentType && xContentType.toLowerCase() === 'nosniff',
        { header: xContentType || 'Missing' },
        'Set X-Content-Type-Options: nosniff to prevent MIME type sniffing.'
    );

    // ---------------------------------------------------------
    // 4. PROTOCOL DOWNGRADE & INSECURE REDIRECT CHECK
    // ---------------------------------------------------------
    console.log('\n--- 4. PROTOCOL DOWNGRADE & INSECURE REDIRECT CHECK ---');

    const redirectRes = await request('/');
    const locationHeader = redirectRes.headers['location'] || '';
    const redirectsToHttp = locationHeader.startsWith('http://');
    logSecurityCheck('SEC-RED-01', 'Transport Security', 'Insecure HTTP Redirect Check (Location Header)', 'Major',
        !redirectsToHttp,
        { status: redirectRes.status, locationHeader: locationHeader },
        'Reverse proxy (Nginx) must pass X-Forwarded-Proto $scheme and ASP.NET Core must use UseForwardedHeaders so 302 redirects retain https:// instead of downgrading to http://.'
    );

    // ---------------------------------------------------------
    // 5. NON-DESTRUCTIVE INJECTION & SANITIZATION PROBE
    // ---------------------------------------------------------
    console.log('\n--- 5. INPUT SANITIZATION & INJECTION PROBES ---');

    // SEC-INJ-01: SQLi Probe in Auth Endpoint
    const sqliLoginRes = await request('/api/v1/auth/login', {
        method: 'POST',
        body: { username: "' OR '1'='1' --", password: "Password123!" }
    });
    const sqliSafe = (sqliLoginRes.status === 401 || sqliLoginRes.status === 400) && !sqliLoginRes.rawText.includes('SqlException');
    logSecurityCheck('SEC-INJ-01', 'Injection Protection', 'SQL Injection Probe in Login Endpoint', 'Critical',
        sqliSafe,
        { status: sqliLoginRes.status, containsSqlError: sqliLoginRes.rawText.includes('SqlException') },
        'Use parameterized queries / ORM (EF Core) to ensure SQL injection resilience.'
    );

    // SEC-INJ-02: Non-destructive XSS Probe in QR Menu Search
    const xssSearchRes = await request(`/api/v1/qr/menu?tableId=1002&token=${creds.testTable.qrToken}&search=${encodeURIComponent('<script>alert(1)</script>')}`);
    const xssSafe = xssSearchRes.status === 200 && !xssSearchRes.rawText.includes('<script>alert(1)</script>');
    logSecurityCheck('SEC-INJ-02', 'Injection Protection', 'XSS Reflection Probe in QR Search Endpoint', 'Major',
        xssSafe,
        { status: xssSearchRes.status, rawReflected: xssSearchRes.rawText.includes('<script>alert(1)</script>') },
        'Ensure all user-supplied search parameters are properly sanitized and not reflected unescaped.'
    );

    // ---------------------------------------------------------
    // 6. IDOR / BROKEN OBJECT LEVEL AUTHORIZATION (BOLA)
    // ---------------------------------------------------------
    console.log('\n--- 6. IDOR & PARAMETER TAMPERING ---');

    // SEC-IDOR-01: Access Non-existent / Arbitrary Order Customer Display
    const idorRes = await request('/api/v1/payments/display/999999');
    const idorSafe = idorRes.status === 404 || idorRes.status === 400 || (idorRes.status === 200 && idorRes.data?.data === null);
    logSecurityCheck('SEC-IDOR-01', 'IDOR Protection', 'Access Customer Payment Display with Arbitrary Order ID', 'Minor',
        idorSafe,
        { status: idorRes.status, dataReturned: idorRes.data },
        'Validate entity ownership and existence before returning display data.'
    );

    // Save security findings to file
    const outputPath = path.join(__dirname, '../../evidence/security-test-results.json');
    fs.writeFileSync(outputPath, JSON.stringify(securityFindings, null, 2), 'utf8');
    console.log(`\n================================================================`);
    console.log(`🛡️ SECURITY AUDIT COMPLETE. Checks: ${securityFindings.length} | Passed: ${securityFindings.filter(r => r.passed).length} | Issues: ${securityFindings.filter(r => !r.passed).length}`);
    console.log(`Saved detailed security report to: ${outputPath}`);
    console.log('================================================================\n');

    return securityFindings;
}

if (require.main === module) {
    runSecuritySuite().catch(err => {
        console.error('Security Suite Fatal Error:', err);
        process.exit(1);
    });
}

module.exports = { runSecuritySuite };
