# Phase 20H-1 — Orders API Contract Fix

## 1. Amplify Failure
The recent Phase 20H commit was pushed to GitHub and the Amplify deployment failed during the build process.

## 2. Exact Build Error
`src/features/dashboard/pages/OrdersListPage.tsx(59,46): error TS2554: Expected 0 arguments, but got 2.`

## 3. Root Cause
The `OrdersListPage.tsx` was updated to support pagination by passing `currentPage` and `pageSize` to `adminApi.getOrders(currentPage, pageSize)`. However, the corresponding API client contract change in `adminApi.ts` and the `PagedResponse<T>` type addition in `types/api.ts` were left uncommitted in the local working tree. Because the local environment had these uncommitted files, the local build passed, but the Amplify environment used the remote `HEAD` version of `adminApi.ts` which still expected 0 arguments.

## 4. Current adminApi Contract
The remote/committed version of `adminApi.getOrders()` accepts 0 arguments and returns `Promise<ApiResponse<OrderResponse[]>>`.
The uncommitted (correct) version in the working tree accepts:
`getOrders(page: number = 1, pageSize: number = 20): Promise<ApiResponse<PagedResponse<OrderResponse>>>`

## 5. Current Backend Contract
The backend `OrdersController.GetOrders` endpoint correctly expects `[FromQuery] PagedRequest request` which maps to pagination query parameters and returns `ApiResponse<PagedResponse<OrderResponse>>`.

## 6. Required Query Parameters
The expected URL with query parameters is: `GET /api/v1/orders?page={page}&pageSize={pageSize}`.

## 7. Response Contract
The backend responds with `ApiResponse<PagedResponse<OrderResponse>>` where `PagedResponse` has properties: `items`, `page`, `pageSize`, `totalCount`, and `totalPages`.

## 8. Files Changed
The correct fix requires committing the already present local changes:
- `frontend/tablo-web/src/services/api/adminApi.ts`: Updated `getOrders` signature to accept `page` and `pageSize` and query the backend correctly.
- `frontend/tablo-web/src/types/api.ts`: Added the `PagedResponse<T>` interface.

*(Note: `OrdersListPage.tsx` is already committed with the correct `getOrders(currentPage, pageSize)` call.)*

## 9. Local npm ci Result
Passed successfully (0 vulnerabilities).

## 10. Local npm run build Result
Passed successfully (`tsc -b && vite build` completed with no errors).

## 11. Lint Result
Passed successfully (0 errors, warnings only).

## 12. RestaurantOwner Verification
The `adminApi.getOrders` correctly handles the `RestaurantOwner` pagination contract, aligning with the backend `OrdersController` expectation.

## 13. PlatformAdmin Verification
The `fetchPlatformOrders` method in `api.ts` correctly handles PlatformAdmin orders, and the existing PlatformAdmin routing optimization from Phase 20G is preserved without any modifications to `adminApi.getPlatformOrders()`.

## 14. Regression Verification
The `apiClient` global serialization behavior remains untouched, ensuring no side effects across other API interactions.

## 15. Deployment Scope
Only the frontend API client and types require updates. No backend deployment is necessary since the backend is already compatible.

## 16. Final Diff
```diff
diff --git a/frontend/tablo-web/src/types/api.ts b/frontend/tablo-web/src/types/api.ts
index faed092..1ae210b 100644
--- a/frontend/tablo-web/src/types/api.ts
+++ b/frontend/tablo-web/src/types/api.ts
@@ -4,3 +4,11 @@ export interface ApiResponse<T = unknown> {
   message?: string;
   errors?: Record<string, string[]>;
 }
+
+export interface PagedResponse<T> {
+  items: T[];
+  page: number;
+  pageSize: number;
+  totalCount: number;
+  totalPages: number;
+}
diff --git a/frontend/tablo-web/src/services/api/adminApi.ts b/frontend/tablo-web/src/services/api/adminApi.ts
index 2bc93f3..3e2e403 100644
--- a/frontend/tablo-web/src/services/api/adminApi.ts
+++ b/frontend/tablo-web/src/services/api/adminApi.ts
@@ -1,7 +1,7 @@
 import { apiClient } from './client';
 import { ENV } from '../../app/config/env';
 import { authStorage } from '../storage/authStorage';
-import type { ApiResponse } from '../../types/api';
+import type { ApiResponse, PagedResponse } from '../../types/api';
 
 // ── Reports types ──────────────────────────────────────────────────────────
 export interface PopularItem {
@@ -188,8 +188,8 @@ export const adminApi = {
   },
 
   // ── Orders ───────────────────────────────────────────────────────────────
-  async getOrders(): Promise<ApiResponse<OrderResponse[]>> {
-    return apiClient<OrderResponse[]>('/orders');
+  async getOrders(page: number = 1, pageSize: number = 20): Promise<ApiResponse<PagedResponse<OrderResponse>>> {
+    return apiClient<PagedResponse<OrderResponse>>(`/orders?page=${page}&pageSize=${pageSize}`);
   },
 
   async getOrderById(id: string): Promise<ApiResponse<OrderResponse>> {
```

## 17. Final Classification
READY FOR MANUAL COMMIT AND PUSH
