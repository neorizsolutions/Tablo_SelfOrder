const { request } = require('playwright');
const fs = require('fs');

(async () => {
  const api = await request.newContext({ baseURL: 'http://localhost:5130' });
  const results = [];

  try {
    // NEG-001: Invalid Password
    const r1 = await api.post('/api/v1/auth/login', { data: { email: 'owner@tablodemo.com', password: 'WrongPassword' } });
    results.push('NEG-001 ' + (r1.status() === 401 ? 'PASS' : 'FAIL') + ' - Status: ' + r1.status());

    // NEG-002: Missing Credentials
    const r2 = await api.post('/api/v1/auth/login', { data: {} });
    results.push('NEG-002 ' + (r2.status() === 400 || r2.status() === 422 ? 'PASS' : 'FAIL') + ' - Status: ' + r2.status());

    // Login for token
    const loginRes = await api.post('/api/v1/auth/login', { data: { email: 'owner@tablodemo.com', password: 'Owner123!' } });
    const loginData = await loginRes.json();
    const token = loginData.token || loginData.accessToken;

    // NEG-004: Restaurant Admin attempts Platform route
    const r4 = await api.get('/api/v1/platform/restaurants', { headers: { 'Authorization': 'Bearer ' + token } });
    results.push('NEG-004 ' + (r4.status() === 403 ? 'PASS' : 'FAIL') + ' - Status: ' + r4.status());

    // NEG-005: Anonymous protected route access
    const r5 = await api.get('/api/v1/admin/dashboard');
    results.push('NEG-005 ' + (r5.status() === 401 ? 'PASS' : 'FAIL') + ' - Status: ' + r5.status());

    // NEG-006 & NEG-023: Cross-tenant (using fake UUID for restaurant ID)
    const fakeId = '00000000-0000-0000-0000-000000000001';
    const r6 = await api.get('/api/v1/admin/restaurants/' + fakeId, { headers: { 'Authorization': 'Bearer ' + token } });
    results.push('NEG-006 ' + (r6.status() === 403 || r6.status() === 404 ? 'PASS' : 'FAIL') + ' - Status: ' + r6.status());

    // NEG-013 & NEG-014: Zero/Negative quantity
    const r13 = await api.post('/api/v1/public/orders', { data: { items: [{ menuItemId: fakeId, quantity: 0 }] } });
    results.push('NEG-013 ' + (r13.status() === 400 ? 'PASS' : 'FAIL') + ' - Status: ' + r13.status());

    const r14 = await api.post('/api/v1/public/orders', { data: { items: [{ menuItemId: fakeId, quantity: -5 }] } });
    results.push('NEG-014 ' + (r14.status() === 400 ? 'PASS' : 'FAIL') + ' - Status: ' + r14.status());

  } catch (err) {
    console.error(err);
  } finally {
    fs.writeFileSync('qa_neg_results.json', JSON.stringify(results));
    console.log('Negative tests finished.', results);
  }
})();
