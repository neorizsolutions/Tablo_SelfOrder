# TABLO Phase 20A — AWS Production Logging Architecture Audit

## 1. Objective
Determine the correct, secure, minimal, and production-appropriate architecture for making TABLO production exception logs available to the Super Admin Exception Logs UI, evaluating AWS Lightsail capabilities, CloudWatch, PostgreSQL, and other alternatives.

## 2. Current Logging Architecture
- **Framework:** Serilog
- **Sinks:** Console, File (`logs/tablo-log-.txt`, wrapped with `Serilog.Sinks.Async`)
- **Context:** Enriched with `CorrelationId`, `UserId`, `Role`, `RestaurantId`, `HttpMethod`, `RequestPath`, `ExceptionType`.
- **API:** `PlatformAdminController` exposes `/api/v1/PlatformAdmin/exception-logs`.
- **Service:** `AwsCloudWatchExceptionLogService` is currently a stub throwing `NotSupportedException`.

## 3. Current Lightsail Configuration
- **AWS Region:** ap-south-1
- **Service Name:** tablo-api (Running, Micro, Scale: 1)
- **Deployment Version:** 9 (Active)
- **Image:** tablo-api.prod-abf7cab.4
- **IAM Credentials:** Hardcoded `AWS_ACCESS_KEY_ID` and `AWS_SECRET_ACCESS_KEY` exist as plaintext environment variables.
- **CloudWatch Configuration:** None present.

## 4. Lightsail Logging Capabilities
- **Supported:** `aws lightsail get-container-log` provides raw standard output (stdout/stderr) from the container.
- **Not Supported:** Lightsail Container Services do **NOT** support native ECS-style CloudWatch log drivers (`awslogs`), FireLens, or Fluent Bit integrations.
- **Not Supported:** Lightsail does **NOT** support attaching an IAM Task Role to containers for application-level AWS service access (it only supports a specific ECR pull role). Accessing AWS services requires injecting long-lived access keys.

## 5. Option A — CloudWatch
- **Description:** Native container integration pushing logs to CloudWatch.
- **Status:** Not supported by Lightsail Container Services.

## 6. Option B — Lightsail Native Logs
- **Description:** Using `aws lightsail get-container-log` to retrieve logs programmatically.
- **Pros:** No extra infrastructure required.
- **Cons:**
  - Logs are unstructured strings, requiring brittle regex/string parsing.
  - No native filtering (e.g., by `CorrelationId`).
  - To filter, the application must pull massive amounts of text into memory.
  - Requires giving the API AWS credentials with `lightsail:GetContainerLog` permissions.
  - Extremely poor performance for UI consumption.
- **Conclusion:** Unsuitable.

## 7. Option C — Serilog AWS Sink (CloudWatch)
- **Description:** Application pushes logs directly to CloudWatch using `Serilog.Sinks.AwsCloudWatch`.
- **Pros:** Full structured logging (JSON), easily queryable via CloudWatch Log Insights or the AWS SDK, persistent, decouple logging from the primary PostgreSQL database.
- **Cons:**
  - Requires long-lived AWS IAM credentials injected as environment variables (since Lightsail lacks IAM Task Roles).
  - High blast radius if credentials are leaked (mitigated by strict IAM scoping).
- **Conclusion:** Feasible, but carries a credential management risk.

## 8. Option D — PostgreSQL Exception Logs
- **Description:** Writing exception logs to a new `ExceptionLogs` table in the existing PostgreSQL database.
- **Pros:** No AWS credentials required, uses existing infrastructure, easy EF Core integration, structured querying.
- **Cons:**
  - "Logging Paradox": If the database fails, the logs describing the failure cannot be written.
  - Bloats the transactional database with high-volume technical logs.
  - Violates the separation of concerns between business data and diagnostic data.
- **Conclusion:** Anti-pattern for high-volume technical exceptions.

## 9. Other AWS-Native Options
- No other native Lightsail logging export options exist.

## 10. IAM / Security Analysis
If Option C (Serilog AWS Sink) is used:
- **Required Permissions:** `logs:PutLogEvents`, `logs:CreateLogStream`, `logs:CreateLogGroup` (scoped strictly to a specific Log Group ARN).
- **Credentials:** Must be provided via environment variables. This is a known risk in Lightsail.
- **Mitigation:** The IAM user must have NO other permissions. It cannot have read access, S3 access, or EC2 access.
- **Data Security:** CloudWatch logs would remain private. The UI API would query CloudWatch using the same restricted credentials, filtering safely before returning to the frontend.

## 11. Performance Analysis
- **Serilog AWS Sink:** Uses background batching and async HTTP calls, so it will not block HTTP request threads.
- **API Retrieval:** Using the AWS SDK to query CloudWatch by `CorrelationId` is highly efficient compared to parsing text files.

## 12. Reliability / Failure Modes
- If CloudWatch is down or rate-limited, Serilog will drop log batches or buffer them locally (depending on configuration). The main API will **NOT** fail.
- If PostgreSQL is down, CloudWatch logs will successfully record the DB connection timeout.

## 13. Cost Analysis
- **CloudWatch Logs:** ~$0.50 per GB ingested, ~$0.03 per GB stored. For a small application, this is pennies per month. Very cost-effective.
- **Lightsail Native:** Free, but unusable for structured querying.
- **PostgreSQL:** Consumes expensive relational storage space over time.

## 14. Recommended Architecture
**RECOMMENDED ARCHITECTURE: Option C — Serilog AWS Sink (CloudWatch)**
Despite the requirement for long-lived IAM credentials, injecting a strictly scoped IAM user is the only viable path to centralized, structured, and resilient logging on Lightsail. It separates diagnostic data from transactional data and survives database outages.

## 15. Why Alternatives Were Rejected
- **Lightsail Native Logs:** Unstructured, unqueryable, and perform poorly at scale.
- **PostgreSQL:** Single point of failure (if DB goes down, logs are lost).

## 16. Required AWS Changes
- Create an IAM Policy scoped exclusively to CloudWatch Logs (`CreateLogGroup`, `CreateLogStream`, `PutLogEvents`, `FilterLogEvents`).
- Create an IAM User (`tablo-logs-svc`) and attach the policy.
- Generate Access Keys.

## 17. Required Application Changes
- Install `Serilog.Sinks.AwsCloudWatch` (or `Serilog.Sinks.Amazon.Kinesis` / `AWSSDK.CloudWatchLogs`).
- Update `appsettings.Production.json` to configure the CloudWatch sink.
- Implement `AwsCloudWatchExceptionLogService` using `AWSSDK.CloudWatchLogs` to query the log group for Exception Logs.

## 18. Required Tests
- Verify Serilog batching does not block API requests.
- Verify AWS SDK queries correctly parse CloudWatch JSON format and map to `ExceptionLogResponse`.

## 19. Required Deployment Steps
- Update Lightsail Container Service environment variables with the new scoped AWS credentials.
- Deploy updated Docker image.

## 20. Rollback Plan
- Remove CloudWatch sink from configuration. The API will revert to local file logging and the UI will return `NotSupportedException`.

## 21. Migration Status
- Migration `20260924133332_AddAuditLogCorrelationId` exists and is valid.
- It has **NOT** been applied to production.

## 22. Dependencies / Remaining Work
- Apply `20260924133332_AddAuditLogCorrelationId` to production.
- Rotate compromised "Admin123!" credentials.
- Rotate the existing, overly broad AWS credentials currently exposed in Lightsail environment variables.
- Resolve custom domain DNS issue.

## 23. Final Classification
**AUDIT COMPLETE — READY FOR IMPLEMENTATION**
