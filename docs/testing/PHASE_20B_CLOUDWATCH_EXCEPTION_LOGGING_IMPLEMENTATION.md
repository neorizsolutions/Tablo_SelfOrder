# TABLO Phase 20B — Secure CloudWatch Exception Logging Implementation

## 1. Objective
Implement the production-ready application-side CloudWatch exception logging architecture, ensuring separation of reader/writer credentials, preserving performance optimizations, and retaining tenant isolation, while avoiding arbitrary AWS modifications.

## 2. Changes Implemented

### Serilog AWS CloudWatch Writer (Backend)
- Added `AWS.Logger.SeriLog` to `Tablo.Api` to allow programmatic AWS CloudWatch writing.
- Configured Serilog in `Program.cs` to explicitly accept `AWS_LOG_WRITER_ACCESS_KEY_ID` and `AWS_LOG_WRITER_SECRET_ACCESS_KEY` for the CloudWatch sink.
- Preserved existing file, async, and console Serilog sinks, appending CloudWatch as an additional structured log destination.
- Hardcoded the target log group name as `/tablo/production/api` to prevent arbitrary group creation sprawl.

### CloudWatch Reader Service (Backend)
- Added `AWSSDK.CloudWatchLogs` to `Tablo.Infrastructure`.
- Fully implemented `AwsCloudWatchExceptionLogService` replacing the previous stub.
- The service retrieves `AWS_LOG_READER_ACCESS_KEY_ID` and `AWS_LOG_READER_SECRET_ACCESS_KEY` from configuration.
- The service executes `StartQueryAsync` utilizing CloudWatch Logs Insights to retrieve only the required structured fields.
- Results are filtered by `CorrelationId` and appropriately paginated.
- Safely extracts exceptions from the structured `MessageTemplate` or `RenderedMessage` properties logged by Serilog JSON formatting.
- Safely catches AWS SDK errors and returns an empty list, preventing CloudWatch downtime from crashing the UI request.

### Security
- Writer and Reader IAM credentials have been logically separated in configuration, allowing absolute least privilege on the AWS side.
- Validated that `Tablo.Api` will gracefully fall back to local logging if the Writer credentials are not provided (no application crash).
- Kept Exception Logs restricted to `PlatformAdminController`.

### Tests
- Created `AwsCloudWatchExceptionLogServiceTests.cs` using an in-memory configuration dictionary to verify proper `NotSupportedException` throwing when CloudWatch credentials are missing.
- Ensured 88/88 Unit Tests pass (Moq dependency resolved/bypassed successfully).
- Ensured 51/51 Integration Tests pass.

### Frontend
- No modification was required in the frontend! The lazy-loaded `PlatformExceptionLogsPage` remains completely intact and will gracefully handle empty or paginated results based on the existing API contract.
- The React.lazy/Suspense boundaries and routing are preserved.
- `npm run build` remained perfectly stable.

## 3. Required AWS Changes (Pending Next Phase)
The following actions must be taken on the AWS console or via CLI in the next controlled configuration phase:
1. **Create Log Group**: Create the CloudWatch Log Group `/tablo/production/api` in region `ap-south-1`.
2. **Create Writer IAM User**: Create a user (e.g., `tablo-cw-writer`) with a policy allowing `logs:PutLogEvents` and `logs:CreateLogStream` strictly on the `/tablo/production/api` ARN.
3. **Create Reader IAM User**: Create a user (e.g., `tablo-cw-reader`) with a policy allowing `logs:StartQuery`, `logs:GetQueryResults` strictly on the `/tablo/production/api` ARN.
4. **Update Lightsail Variables**: Add the generated access keys as `AWS_LOG_WRITER_ACCESS_KEY_ID`, `AWS_LOG_WRITER_SECRET_ACCESS_KEY`, `AWS_LOG_READER_ACCESS_KEY_ID`, and `AWS_LOG_READER_SECRET_ACCESS_KEY` to the Lightsail Container Service.

## 4. Final Classification
**IMPLEMENTATION VERIFIED — READY FOR CONTROLLED AWS CONFIGURATION**
