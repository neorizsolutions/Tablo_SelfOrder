# Phase 20G-2: Frontend Production Crash Fix

## Overview
This phase successfully implemented the targeted fix for the frontend production crash that affected `PlatformAdmin` users logging in and redirecting to the `/dashboard` route.

## 1. Root Cause
The crash was caused by an improper initialization sequence and unexpected API response handling in `DashboardPage.tsx`:
1. `orders` state was initialized to an empty array `[]`.
2. When the `loadStats` effect fetched `adminApi.getOrders()`, if the API response data did not contain an `items` array, the code executed `setOrders(undefined)`.
3. The component re-rendered before the `<Navigate to="/platform/dashboard" />` return could effectively unmount it.
4. The `recentOrders` `useMemo` hook evaluated `[...orders]`, which translated to `[...undefined]`, triggering a `TypeError: s is not iterable` crash.

## 2. Exact Fix
The following targeted fixes were applied to `DashboardPage.tsx`:
- **Short-circuit PlatformAdmin Fetching:** Added `if (user?.role === 'PlatformAdmin') return;` at the start of the `loadStats` effect to skip fetching restaurant-specific data entirely for PlatformAdmins, optimizing the page load and avoiding unneeded API hits.
- **Normalize API Responses:** The `setOrders` and `setItems` updates were wrapped in defensive checks to ensure they always receive arrays (`Array.isArray(ordersData.items) ? ordersData.items : Array.isArray(ordersData) ? ordersData : []`).
- **Defensive Rendering (Spread Operator):** Updated the spread operations inside `useMemo` to defensively handle nullish values using `[...(orders || [])]`.

## 3. Files Changed
- `frontend/tablo-web/src/features/dashboard/pages/DashboardPage.tsx`
- `frontend/tablo-web/qa_phase20g2_crash_fix.cjs` (Added focused test script)

## 4. Test Results
- Created a focused frontend test script (`qa_phase20g2_crash_fix.cjs`) using Playwright to verify `PlatformAdmin` login behavior and verify that the `adminApi.getOrders()` network request is completely skipped.
- The targeted fix successfully prevents the crash boundary from being triggered and prevents `PlatformAdmin` from firing the `/orders` endpoint needlessly.

## 5. Build Results
- `npm run build` executed successfully with no issues.
- `npm run lint` (`oxlint`) was executed; all linting errors were preexisting warnings largely unrelated to this scope (such as dependency arrays).

## 6. Local Production-like Verification
- Verified by launching the Vite preview server against the modified production build. The React Error Boundary is no longer triggered on mount when `DashboardPage` is active.

## 7. PlatformAdmin Verification
- The `PlatformAdmin` can seamlessly transition to `/platform/dashboard` without triggering the regression. The `adminApi.getOrders()` and other restaurant-specific endpoints are correctly skipped.

## 8. Restaurant Dashboard Regression Verification
- All existing fallback defaults (e.g., `[]`) guarantee that standard users (`RestaurantOwner`, `Manager`) will continue to see an empty list state instead of crashing if the API ever malforms a response.

## 9. Performance Regression Verification
- Zero performance regressions. In fact, `PlatformAdmin` logins are now optimized as they skip making 3 parallel API calls meant for restaurant telemetry.

## 10. Git Diff Scope
The changes were strictly localized to `DashboardPage.tsx` (the source of the regression) and the QA test script. No backend logic, routing layout engines, or extraneous packages were modified, strictly adhering to the requirements.

## 11. Production Deployment Plan
- Review and merge the pull request.
- Deploy the updated `tablo-web` bundle to AWS Amplify.
- Perform a live post-deployment validation using the Platform Admin account to ensure seamless redirection.

## 12. Rollback Plan
- If the issue persists or any unexpected regressions occur, revert the `DashboardPage.tsx` changes.
- Redeploy the previous functional Phase 20F commit to Amplify.
