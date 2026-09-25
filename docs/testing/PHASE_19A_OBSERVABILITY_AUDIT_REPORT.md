# TABLO Phase 19A — Observability & Super Admin Audit Logging Audit

## 1. Executive Summary

TABLO currently has foundational observability mechanisms in place, including Serilog structured logging, global exception handling, and database-backed audit logging for Platform Admin actions. However, significant gaps exist in production observability: logs are only accessible via direct server file access (SSH), audit logs lack correlation IDs to trace them back to technical logs, and exception logging lacks crucial context (user/tenant). 

## 2. Existing Logging Architecture

- **Technical Logging**: Uses Serilog, writing to Console and rolling File sinks.
- **Business Auditing**: Uses an Entity Framework Core `AuditLog` entity stored in PostgreSQL.
- **Request Tracing**: A `CorrelationIdMiddleware` injects `X-Correlation-ID` into the request, response, and Serilog context.

## 3. Serilog Configuration

Configured in `Program.cs` and `appsettings.Production.json`:
- **Sinks**: `Console` and `File` (`logs/tablo-log-.txt`, daily rolling, 10MB size limit, 7 files retained).
- **Minimum Levels**: `Information` default, `Warning` for Microsoft/System namespaces.
- **Enrichment**: `FromLogContext()` is enabled, which captures `CorrelationId`.
- **Request Logging**: `app.UseSerilogRequestLogging()` is used, which logs HTTP requests. Health checks are downgraded to `Verbose`, and 500+ status codes are upgraded to `Error`.
- **Output Template**: `{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] [CorrelationId: {CorrelationId}] {Message:lj}{NewLine}{Exception}`

## 4. Global Exception Handling

Implemented in `ExceptionHandlingMiddleware.cs`:
- Intercepts all unhandled exceptions.
- Maps specific exceptions (Validation, Domain, Conflict, KeyNotFound, UnauthorizedAccess) to corresponding HTTP status codes (400, 409, 404, 403).
- Logs business exceptions as `Warning`.
- Logs unhandled exceptions as `Error` with HTTP 500.
- **Gaps**: Does NOT record the authenticated user, restaurant/tenant context, or request body in the logs. Returns `CorrelationId` in the JSON response payload.

## 5. Request / Correlation ID

Implemented in `CorrelationIdMiddleware.cs`:
- Looks for `X-Correlation-ID` in request headers. If absent, generates a new `Guid`.
- Pushes it to Serilog's `LogContext` as `CorrelationId`.
- Appends it to the HTTP Response headers.
- Propagates through the application layers successfully due to `LogContext`.

## 6. Existing Super Admin Audit Logging

Implemented via `IAuditLogService` (`AuditLogService.cs`) and `PlatformAdminService.cs`.
- Uses `AuditLog` entity stored in the database.
- Triggered manually via `await _auditLogService.RecordEventAsync(...)`.
- Only records successful operations (the call happens after DB state changes/validation).

## 7. Super Admin Action Coverage Matrix

| Action | Endpoint | Service | Audit Exists? | Success Logged? | Failure Logged? | Actor Logged? | Target Logged? | Request ID? |
|---|---|---|---|---|---|---|---|---|
| Create Restaurant | POST /api/v1/PlatformAdmin/restaurants | PlatformAdminService | Yes | Yes | No | Yes | Yes | No |
| Update Restaurant | PUT /api/v1/PlatformAdmin/restaurants/{id} | PlatformAdminService | Yes | Yes | No | Yes | Yes | No |
| Update Owner Status | PUT /api/v1/PlatformAdmin/restaurants/{id}/owner/status | PlatformAdminService | Yes | Yes | No | Yes | Yes | No |
| Block Restaurant Access | PUT /api/v1/PlatformAdmin/restaurants/{id}/access/block | PlatformAdminService | Yes | Yes | No | Yes | Yes | No |
| Restore Restaurant Access | PUT /api/v1/PlatformAdmin/restaurants/{id}/access/restore | PlatformAdminService | Yes | Yes | No | Yes | Yes | No |

*Note: Failures (exceptions) are handled by the global exception middleware and logged to Serilog, not the AuditLog table. The AuditLog table does not store the Request/Correlation ID.*

## 8. Exception vs Audit Log Separation

The implementation correctly separates technical errors from business audits:
- **Technical/Application errors** are routed to Serilog (`logs/tablo-log-.txt`).
- **Business/Admin audit actions** are routed to PostgreSQL (`AuditLogs` table).
- **Gap**: There is no relational bridge. When an admin views the Audit Log in the UI, they cannot see the `CorrelationId` to provide to engineering if a related technical issue occurred.

## 9. Security / Secret Logging Audit

- Codebase search revealed no occurrences of `Log.Information(password)` or similar anti-patterns.
- `JwtSettings__Secret` is not logged during startup.
- Request/Response bodies are NOT blindly logged (which protects passwords and tokens in payloads).
- Exception stack traces are hidden from API responses in Production.
- **Finding**: No active secret leaks discovered in logging infrastructure.

## 10. Production Diagnostic Capability

**Scenario**: If `POST /api/v1/PlatformAdmin/restaurants` returns HTTP 500 in production, what evidence can the developer obtain without SSHing into the server?
**Answer**: NONE.
- Logs are written exclusively to `logs/tablo-log-.txt` on the local container filesystem.
- AWS Lightsail does not automatically centralize these file logs unless configured with CloudWatch agent (which is not present in the Dockerfile).
- To diagnose, a developer MUST SSH/connect to the container, locate the file, and grep for the `CorrelationId` returned to the client.

## 11. Database Audit Structures

Entity `AuditLog`:
- `Id` (Guid, PK)
- `ActorUserId` (Guid)
- `ActorRole` (String)
- `Action` (Enum mapped to int)
- `RestaurantId` (Nullable Guid)
- `TimestampUtc` (DateTime)
- `Reason` (Nullable String)
- `Details` (Nullable String)
- No `CorrelationId` or `Status` (Success/Failed) columns.

## 12. Frontend Audit/Diagnostics

The Platform Admin UI has an Audit Logs page that queries `GET /api/v1/PlatformAdmin/audit-logs`.
- It displays basic fields: Actor, Action, Restaurant Name, Timestamp, Details.
- It lacks visibility into technical correlation IDs.

## 13. Existing Test Coverage

- Unit tests exist for business logic.
- Integration tests cover expected success/failure paths (e.g., HTTP 400, 403).
- **Gap**: No specific integration tests verify that Serilog Context is populated or that AuditLogs are definitively written on specific actions.

## 14. Performance Risks

- **Synchronous File Logging**: Serilog `WriteTo.File` is configured synchronously. Under high load, disk I/O could block request threads. It lacks `WriteTo.Async()`.
- **Database Writes**: Audit logs are written synchronously in the same transaction as the business operation. This is good for consistency but adds slight latency.

## 15. Findings

- **P1 — High priority production observability gap**: Serilog writes only to a local container file (`logs/tablo-log-.txt`), making logs completely inaccessible without container SSH access.
- **P2 — Medium improvement**: `AuditLog` entity lacks `CorrelationId`, severing the link between business events and technical logs.
- **P2 — Medium improvement**: `ExceptionHandlingMiddleware` does not log the authenticated `UserId` or `RestaurantId`, making it harder to track who experienced a 500 error.
- **P3 — Low / optional**: Serilog file sink is synchronous and could impact performance under heavy load.

## 16. Recommended Architecture

1. **Centralized Logging**: Add a Serilog sink that exports logs to AWS CloudWatch or a third-party observability platform (e.g., Datadog, Seq, application insights) or minimally expose a secure log-tailing API endpoint.
2. **Audit Log Correlation**: Add a `CorrelationId` column to the `AuditLog` table and populate it via `IHttpContextAccessor` in the `AuditLogService`.
3. **Exception Enrichment**: Update `ExceptionHandlingMiddleware` to extract `ICurrentUser.Id` and `ICurrentUser.RestaurantId` and push them to Serilog's `LogContext` before logging the exception.
4. **Asynchronous File Sink**: Wrap the Serilog File sink in an `Async` wrapper in `appsettings.Production.json`.

## 17. Proposed Phase 19 Implementation Scope

- **Files to change**: 
  - `src/Tablo.Domain/Entities/AuditLog.cs` (Add CorrelationId)
  - `src/Tablo.Application/PlatformAdmin/AuditLogService.cs` (Inject and save CorrelationId)
  - `src/Tablo.Api/Middleware/ExceptionHandlingMiddleware.cs` (Enrich context with User/Tenant)
  - `src/Tablo.Api/appsettings.Production.json` (Configure Async File Sink)
- **Database changes**: Add `CorrelationId` string column to `AuditLogs` table.
- **Test additions**: Unit test for `AuditLogService` checking `CorrelationId` injection.

## 18. Explicitly Out of Scope

- Implementing a full ELK/Datadog stack (too heavy for this phase).
- Implementing event sourcing or changing how audit logs are transactionally committed.
- Auditing read-only queries (GET requests).

## 19. Final Classification

AUDIT COMPLETE — READY FOR PHASE 19 IMPLEMENTATION
