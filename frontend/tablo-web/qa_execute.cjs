const { chromium } = require('playwright');
const fs = require('fs');

(async () => {
  const browser = await chromium.launch();
  const context = await browser.newContext();
  const page = await context.newPage();
  const results = [];

  try {
    // NORM-001 & 002: Login attempts
    console.log('Testing NORM-001/002 Login...');
    await page.goto('http://localhost:5173/login');
    await page.fill('input[type="email"]', 'owner@tablodemo.com'); // Seeded restaurant admin
    await page.fill('input[type="password"]', 'Owner123!'); 
    await page.click('button[type="submit"]');
    
    await page.waitForTimeout(2000);
    const url = page.url();
    if (url.includes('/dashboard') || url.includes('/admin')) {
      results.push('NORM-001 PASS: Logged in successfully, URL: ' + url);
    } else {
      results.push('NORM-001 FAIL: Did not redirect to dashboard, URL: ' + url);
    }

    // Capture token if possible
    await page.evaluate(() => localStorage.clear());

    // Platform admin login
    await page.goto('http://localhost:5173/login');
    await page.fill('input[type="email"]', 'admin@tablo.com'); // Platform admin
    await page.fill('input[type="password"]', 'Admin123!');
    await page.click('button[type="submit"]');
    await page.waitForTimeout(2000);
    const url2 = page.url();
    if (url2.includes('/platform') || url2.includes('/admin')) {
      results.push('NORM-002 PASS: Platform Admin logged in, URL: ' + url2);
    } else {
      results.push('NORM-002 FAIL: URL: ' + url2);
    }
    
    // NORM-003: Logout
    await page.evaluate(() => localStorage.clear());
    await page.goto('http://localhost:5173/platform/dashboard');
    await page.waitForTimeout(1000);
    if (page.url().includes('/login')) {
      results.push('NORM-003 PASS: Protected route redirected to login');
    } else {
      results.push('NORM-003 FAIL: Protected route accessed without auth');
    }

    console.log('Results so far:', results);
  } catch (err) {
    console.error('Error:', err);
  } finally {
    await browser.close();
    fs.writeFileSync('qa_results.json', JSON.stringify(results));
  }
})();
