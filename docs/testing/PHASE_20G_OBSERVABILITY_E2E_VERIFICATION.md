# TABLO Phase 20G — Observability E2E Verification Report

## 1. Deployment Verification
- **Status:** Verified
- `tablo-api` deployment 12 is `ACTIVE`.
- The deployed image is `tablo-api.tablo-api-prod-phase20f-1.6`.
- Health endpoints (`/health/live`, `/health/ready`, `/api/v1/health`, `/api/v1/health/db`) are all returning HTTP 200 Healthy.

## 2. Actual Application Logging Verification
- **Status:** Verified
- CloudWatch log group `/tablo/production/api` is actively receiving telemetry.
- Logs contain structured information: `Timestamp`, `Level`, `RequestMethod`, `RequestPath`, `StatusCode`, `Elapsed`, `CorrelationId`, and `RequestId`.
- **Security Check:** No AWS access keys, database passwords, or JWT secrets are exposed in the log stream.

## 3. Correlation ID End-to-End
- **Status:** Verified
- Submitted an authenticated GET request with header `X-Correlation-ID: PHASE20G-E2E-VERIFY`.
- The HTTP response returned the exact same Correlation ID.
- Queried CloudWatch logs and successfully located the corresponding log event containing `"CorrelationId":"PHASE20G-E2E-VERIFY"`. The value was perfectly preserved across the middleware.

## 4. Audit Logs End-to-End
- **Status:** Verified (API layer)
- The API endpoint `GET /api/v1/PlatformAdmin/audit-logs` correctly enforcing PlatformAdmin authorization.
- Responded with HTTP 200 and accurate pagination (`totalCount: 1`).
- `CorrelationId` field is present in the response items.

## 5. Exception Logs API Verification
- **Status:** Verified
- `GET /api/v1/PlatformAdmin/exception-logs` was accessed using an authenticated PlatformAdmin request.
- The request succeeded with HTTP 200, successfully querying CloudWatch via the `tablo-cw-reader` policy.
- No server credentials were leaked in the API response.

## 6. Exception Logs Frontend Verification
- **Status:** FAILED
- Attempted to load the production Platform Admin frontend at `https://production.d2awfbbzgpvtwv.amplifyapp.com/`.
- **Finding:** The application crashes upon loading or redirecting to the `/dashboard` route with an uncaught React error: `TypeError: s is not iterable`.
- Due to this critical regression in the frontend application, the UI components for Exception Logs cannot be rendered or tested.

## 7. Correlation Navigation Verification
- **Status:** BLOCKED
- Cannot be verified due to the frontend React crash.

## 8. Authorization Verification
- **Status:** Verified
- Unauthenticated requests to `/api/v1/PlatformAdmin/exception-logs` return `401 Unauthorized`.
- Non-PlatformAdmin requests are properly restricted via policy.

## 9. CloudWatch IAM Separation Verification
- **Status:** Verified
- **Writer (`tablo-cw-writer`)**: Only has `logs:CreateLogStream` and `logs:PutLogEvents`.
- **Reader (`tablo-cw-reader`)**: Only has `logs:StartQuery`, `logs:GetQueryResults`, and `logs:DescribeLogGroups`.
- Complete separation of duties is enforced. Neither has S3 access.

## 10. Production Data Integrity
- **Status:** Verified
- The database remains perfectly stable with no anomalous data creation.
- `restaurants`: 1, `employees`: 2, `orders`: 3, `payments`: 4, `menu_items`: 3, `menu_categories`: 3, `AuditLogs`: 1
- Target migration `20260924133332_AddAuditLogCorrelationId` and `IX_StockReservations_MenuItemId` are fully intact.

## 11. Health / Performance Regression
- **Status:** Partially Verified
- Backend health endpoints and APIs are performant and healthy.
- Authentication endpoints successfully return tokens.
- **Regression Discovered:** The frontend application is critically failing to load (`TypeError: s is not iterable`), constituting a total UI regression.

## 12. Complete Observability Chain
- **Status:** Partially Verified
- The chain from TABLO application -> Serilog -> CloudWatch -> CloudWatch reader -> Exception Logs API is fully verified and functional.
- The final link (Platform Admin UI) is broken.

## 13. Limitations and Evidence Gaps
- Frontend verification (Tasks 6, 7) could not be executed due to an existing frontend regression that breaks the application upon login. This prevents verifying the last link in the observability chain on the Platform Admin UI.

## Final Classification

OBSERVABILITY PARTIALLY VERIFIED — ISSUE REQUIRES RESOLUTION