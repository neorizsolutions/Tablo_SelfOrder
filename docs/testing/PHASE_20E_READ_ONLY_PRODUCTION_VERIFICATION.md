# TABLO Phase 20E — Read-Only Production Verification

## 1. Production AWS Verification
**Status:** BLOCKED — ExpiredTokenException
- Could not verify the active deployment version, running image, or container health via AWS CLI because the local AWS session token (`AWS_SESSION_TOKEN`) expired. (Note: Endpoints are alive so a deployment is running).

## 2. Production Database Schema Verification
- **AuditLogs Table:** Verified via SSH Tunnel.
- **CorrelationId Column:** Verified (`character varying`, MaxLen: 100, Nullable: YES).
- **__EFMigrationsHistory:** Verified. `20260924133332_AddAuditLogCorrelationId` occurrences: 0 (The migration was applied manually in Phase 20D due to DDL privilege restrictions, so the EF history record was not automatically inserted).

## 3. Database Integrity Snapshot
Read-only counts:
- `restaurants`: 1
- `employees`: 2
- `orders`: 3
- `payments`: 4
- `restaurant_tables`: 0
- `menu_items`: 3
- `menu_categories`: 3
- `AuditLogs`: 1

## 4. Health Endpoints
- `GET /health/live`: 200 OK
- `GET /health/ready`: 200 OK (Checks: ApplicationDbContext: Healthy)
- `GET /api/v1/health`: 200 OK
- `GET /api/v1/health/db`: 200 OK

## 5. Audit Log API
- `GET /api/v1/PlatformAdmin/audit-logs`: 200 OK.
- Response contains pagination fields (`page: 1, pageSize: 20`).
- `CorrelationId` field is present in the items (`null` for existing items).

## 6. Correlation ID Verification
- Hit `/api/v1/PlatformAdmin/audit-logs` with header `X-Correlation-ID: TEST-CORRELATION-123`.
- Response mirrored the header successfully in `Returned Headers`.
- **AuditLogs Count:** Checked after the request, remains 1. The GET request to the read-only endpoint correctly does NOT produce an audit log.

## 7. CloudWatch Configuration
**Status:** BLOCKED — ExpiredTokenException
- Could not verify log retention and IAM permissions because the local AWS session token has expired.

## 8. Application Environment Readiness
- `containers.json` contains:
  - `AWS_LOG_WRITER_ACCESS_KEY_ID`: PRESENT
  - `AWS_LOG_WRITER_SECRET_ACCESS_KEY`: PRESENT
  - `AWS_LOG_READER_ACCESS_KEY_ID`: PRESENT
  - `AWS_LOG_READER_SECRET_ACCESS_KEY`: PRESENT

## 9. Source-to-Config Compatibility
- Verified `AwsCloudWatchExceptionLogService.cs` strictly uses `AWS_LOG_READER_*` variables for `AmazonCloudWatchLogsClient`.
- Verified `Program.cs` Serilog initialization strictly uses `AWS_LOG_WRITER_*` variables for AWS Logger setup.
- Reader is not used for writes, writer is not used for reads.
- `PlatformAdminController.cs` retains `[Authorize(Roles = "PlatformAdmin")]`.
- No public exception log endpoint exists.

## 10. Secret Safety Scan
- **AWS access/secret keys:** FOUND (in `.env`, `containers.json`).
- **JWT secrets:** FOUND (in `.env`, `containers.json`).
- **Database passwords:** FOUND (in `.env`, `containers.json`).

## 11. Production Deployment Decision
**BLOCKED — ISSUE REQUIRES RESOLUTION**

## 12. Findings & Recommendations
- **Finding 1:** The local AWS session token has expired (`ExpiredTokenException`), preventing verification of the active Lightsail container, CloudWatch log group retention, and IAM permissions (Steps 1 & 7).
- **Finding 2:** `__EFMigrationsHistory` does not contain the `20260924133332_AddAuditLogCorrelationId` record because the column was added manually via an SSH tunnel in Phase 20D. An INSERT statement is needed for EF Core to properly track this migration and prevent future schema drift errors on restart/seed.
- **Action:** Refresh the AWS STS credentials and manually execute the `__EFMigrationsHistory` insert.

FINAL CLASSIFICATION MUST BE EXACTLY ONE:
BLOCKED — ISSUE REQUIRES RESOLUTION
