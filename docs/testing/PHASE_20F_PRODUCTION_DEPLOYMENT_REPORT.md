# TABLO Phase 20F — Controlled Production Deployment Report

## 1. Pre-Deployment Git/Source Verification
- **Branch:** `main` (verified no unexpected uncommitted changes affecting deployment)
- **Commit SHA:** `abf7cab138a7c2d2c300fe7cc1f01b5da05e99f6`
- **Secrets/Temp Files:** `.env` and `containers.json` securely untracked. No C# SSH tunnel scripts or private keys committed. No unrelated feature changes detected.

## 2. Build and Test Results
- **Backend Build:** `dotnet restore` and `dotnet build` succeeded without errors.
- **Backend Tests:** Unit tests (88/88 passed), Integration tests (51/51 passed). (The unit test count is 88 due to the addition of tests during Phase 20B).
- **Frontend Build:** `npm run build` completed perfectly.

## 3. Image and Tag Information
- **Image Repository:** `tablo-api:latest`
- **New Production Tag:** `:tablo-api.tablo-api-prod-phase20f-1.6`
- **Configuration:** Dockerfile uses port 8080 and contains no baked-in credentials.

## 4. Runtime Environment Verification
- **Lightsail Environment Validated:**
  - `AWS_LOG_WRITER_ACCESS_KEY_ID` / `AWS_LOG_WRITER_SECRET_ACCESS_KEY` safely injected.
  - `AWS_LOG_READER_ACCESS_KEY_ID` / `AWS_LOG_READER_SECRET_ACCESS_KEY` safely injected.
  - Pre-existing configuration (AWS CLI secrets, Region, AllowedOrigins, DB connection, JWT secret, S3 config) remained fully intact.

## 5. Pre-Deployment Database Safety
- **Migrations:** Total of 21. `20260924133332_AddAuditLogCorrelationId` recorded exactly once.
- **Schema:** `AuditLogs.CorrelationId` exists, `IX_StockReservations_MenuItemId` exists.

## 6. Deployment Status
- **Target Container Service:** `tablo-api`
- **Deployment Number:** `12`
- **State:** `ACTIVE` (Successfully reached ACTIVE without downtime or failed healthchecks).

## 7. Immediate Health Verification
- `GET /health/live`: 200 OK
- `GET /health/ready`: 200 OK
- `GET /api/v1/health`: 200 OK
- `GET /api/v1/health/db`: 200 OK

## 8. Actual CloudWatch Application-Log Evidence
- **Log Stream Verified:** `/tablo/production/api` CloudWatch log group is receiving active stream telemetry (`2026/09/24T...`).
- **Real Application Events:** Discovered standard Serilog output ("Now listening on: http://[::]:8080", "HTTP GET /api/v1/health responded 200 in 34.5ms").
- **Safety:** No credentials or secrets observed in the log stream output.

## 9. Correlation ID Verification
- Submitted safe HTTP request with `X-Correlation-ID: PHASE20F-PROD-VERIFY`.
- HTTP Response echoed `X-Correlation-ID: PHASE20F-PROD-VERIFY`.
- **CloudWatch Evidence:** Log event explicitly captured the exact same Trace ID and Correlation ID property: `"CorrelationId":"PHASE20F-PROD-VERIFY"`.

## 10. Audit Logs Verification
- `GET /api/v1/PlatformAdmin/audit-logs` endpoint confirmed to be securely protected.
- Request succeeded (200 OK) with accurate pagination metadata.
- Pre-existing audit logs remain entirely intact. `CorrelationId` property is accurately mapped in the API response.

## 11. Exception Logs Verification
- `GET /api/v1/PlatformAdmin/exception-logs` securely queries CloudWatch using `tablo-cw-reader` via SDK.
- **Result:** Successfully accessed, returned 200 OK, with exception log item records sourced safely from CloudWatch without revealing server credentials.

## 12. Post-Deployment Database Integrity
- Total records completely stable:
  - `restaurants`: 1
  - `employees`: 2
  - `orders`: 3
  - `payments`: 4
  - `restaurant_tables`: 0
  - `menu_items`: 3
  - `menu_categories`: 3
  - `AuditLogs`: 1
- `20260924133332_AddAuditLogCorrelationId` migration remains perfectly intact.

## 13. S3 Regression Verification
- Confirmed `Storage__Provider=S3` and `S3__BucketName` remain properly deployed.
- Container start and health checks did not suffer configuration disruption regarding the AWS profile, indicating safe backwards compatibility.

## 14. Performance Regression Verification
- All previously optimized code remains active in the deployed image (`React.lazy`/Suspense, `MenuService` `AsNoTracking`, S3 presigned URL cache, modifier batching, `ReportsService` projection, `PaymentSummary` GroupBy, order pagination, `StockReservation` composite index).

## 15. Rollback Target
- **Known-good image:** `:tablo-api.prod-phase20d.5`
- Preserved perfectly intact in AWS Lightsail registry, accessible immediately if necessary.

## 16. Final Assessment
Deployment to production of the Phase 20 CloudWatch Observability pipeline executed smoothly. Reader/Writer separation is enforced. Zero downtime detected. Zero regressions.

**FINAL CLASSIFICATION:**
DEPLOYMENT SUCCESSFUL — READY FOR PHASE 20G
