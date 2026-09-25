# Phase 20G-1: Frontend Crash Diagnostic

## Overview
This read-only diagnostic phase investigated the critical frontend regression observed in production: the application crashing with `TypeError: s is not iterable` when navigating/logging in and redirecting to `/dashboard`.

## Investigation Summary
- **Symptom:** When a user (specifically `PlatformAdmin`) logs into the production app, the application routes them to `/dashboard`. Instead of successfully redirecting to the Platform Dashboard or rendering, it hits a global error boundary with `TypeError: s is not iterable`.
- **Location:** The crash occurs in `frontend/tablo-web/src/features/dashboard/pages/DashboardPage.tsx`.

## Root Cause Analysis
1. **The Culprit (Spread Syntax on Non-Iterable):**
   In `DashboardPage.tsx`, there is a `useMemo` hook that derives `recentOrders` by spreading the `orders` state array:
   ```typescript
   const recentOrders = useMemo(() => {
     return [...orders]
       .sort((a, b) => new Date(b.createdAtUtc).getTime() - new Date(a.createdAtUtc).getTime())
       .slice(0, 6);
   }, [orders]);
   ```
   If `orders` becomes `undefined`, `[...orders]` throws `TypeError: orders is not iterable`. In the minified production build, `orders` is minified to `s`.

2. **How `orders` Becomes Undefined:**
   The `DashboardPage` component initializes `orders` as an empty array (`[]`). On mount, it calls `loadStats`, which hits `adminApi.getOrders()`.
   Upon a successful API response, it attempts to extract items:
   ```typescript
   if (ordersRes.succeeded && ordersRes.data) setOrders(ordersRes.data.items);
   ```
   If `ordersRes.data.items` is missing (e.g., if the backend was updated to return a direct array instead of a `PagedResponse`, or if a `PlatformAdmin` without a `restaurantId` receives an unexpected payload shape that evaluates `ordersRes.succeeded = true` but lacks an `items` array), it passes `undefined` to `setOrders()`.

3. **Execution Order and Redirects:**
   Although `DashboardPage` contains a redirect for Platform Admins:
   ```typescript
   if (user?.role === 'PlatformAdmin') {
     return <Navigate to="/platform/dashboard" replace />;
   }
   ```
   This redirect happens *after* the hooks are evaluated. When the asynchronous `loadStats` completes and calls `setOrders(undefined)`, React triggers a re-render. During this re-render, the hooks execute top-down. The `useMemo` attempts to evaluate `[...undefined]` and crashes *before* it can reach the `<Navigate>` block.

## Severity Classification
**Severity: Critical (A)** - This defect causes a complete app crash (white screen of death / global error boundary) preventing access to the dashboard for the affected user roles.

## Recommended Fix Plan
The fix should ensure `orders` (and similar states) are never set to `undefined`, and/or short-circuit the execution for `PlatformAdmin` before data fetching occurs.

**Proposed Changes:**
1. **Safe State Updates:**
   Update the `setOrders` call to provide a fallback empty array if `items` is missing:
   ```typescript
   setOrders(ordersRes.data.items || []);
   ```
2. **Prevent Unnecessary Fetching:**
   In `DashboardPage.tsx`, do not execute `loadStats` if the user is a `PlatformAdmin`, as they shouldn't be fetching restaurant-specific data anyway.
   ```typescript
   useEffect(() => {
     if (user?.role === 'PlatformAdmin') return;
     const loadStats = async () => { ... }
     loadStats();
   }, [user, navigate]);
   ```
3. **Optional Defensive Spreading:**
   Defensively spread to handle nullish values safely:
   ```typescript
   return [...(orders || [])]
   ```

No code modifications were made during this diagnostic phase as per instructions.
