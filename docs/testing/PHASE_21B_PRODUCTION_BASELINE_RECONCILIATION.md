# Phase 21B — Active Code & Production Baseline Reconciliation

## 1. Production Baseline
- **Production Backend Image**: `tablo-api.tablo-api-prod-phase20f-1.6` (found in `containers.json`).
- **Production Deployment Version**: Phase 20F/20I (Exception Logs APIs and Observability are confirmed operational in production).
- **Status**: The production deployment was evidently built and pushed from a "dirty" (uncommitted) local working tree. The local backend changes are structurally identical to what is currently deployed in production.

## 2. Local Git Baseline
- **Current Branch**: `production`
- **Current HEAD**: `20ff4d4 feat: add platform exception logs UI`
- **Working Tree**: Contains extensive uncommitted backend modifications and untracked files.

## 3. Backend Reconciliation
The untracked backend files (`ExceptionLogModels.cs`, `IExceptionLogService.cs`) and modified files (`PlatformAdminController.cs`, `OrderService.cs`) are the exact implementation backing the features currently running in production. They are required by the currently deployed backend, do not exist in HEAD, and MUST be committed to preserve the source code for the production implementation.

## 4. Observability Reconciliation
| Source File | Commit Status | Production Status | Required Action |
|-------------|---------------|-------------------|-----------------|
| `AuditLogModels.cs`, `AuditLogService.cs` | Modified | Deployed | Commit |
| `ExceptionHandlingMiddleware.cs` | Modified | Deployed | Commit |
| `ExceptionLogModels.cs`, `IExceptionLogService.cs` | Untracked | Deployed | Commit |
| `Logging/` services | Untracked | Deployed | Commit |

## 5. Migration Reconciliation
- **Untracked Migrations**: `20260924084323_AddStockReservationCompositeIndex`, `20260924133332_AddAuditLogCorrelationId`.
- **Status**: These migrations correspond to the actual schema state in production (Stock Reservation performance indexes and Audit Log Correlation IDs). 
- **Action**: They are required for both future local development and parity with production. They MUST be committed. Do not delete them.

## 6. Backend Modified Files
All modified files in `src/Tablo.Application/Services/` (e.g., `OrderService.cs` for N+1 batching fixes and pagination), `src/Tablo.Api/Controllers/`, and `src/Tablo.Infrastructure/` fall under classification **A (Required production implementation)**.

## 7. Test Reconciliation
The untracked integration and unit tests (`OrderPaginationTests.cs`, `ReportsIntegrationTests.cs`, `ReportsServiceUnitTests.cs`) cover the exact features (Order Pagination, Reports) modified in the uncommitted backend changes. They are highly valuable production-support tests and should be committed.

## 8. appsettings.Production.json Findings
- **Local Modification**: The local diff ONLY contains legitimate production configuration changes (wrapping the Serilog `File` sink inside an `Async` wrapper for performance).
- **Secrets**: The modification itself introduces NO SECRETS. (Note: The existing tracked file does contain production secrets in Git history, but the local uncommitted diff does not alter them).

## 9. Production vs Local Matrix

| Component | Local State | Git State | Production State | Action |
|-----------|-------------|-----------|------------------|--------|
| **Exception Logs API** | Implemented | Untracked | Deployed | Commit |
| **Audit Logs (Correlation)** | Implemented | Modified | Deployed | Commit |
| **CloudWatch / Serilog** | Implemented | Modified | Deployed | Commit |
| **Inventory / N+1 Fix** | Implemented | Modified | Deployed | Commit |
| **Order Pagination** | Implemented | Modified | Deployed | Commit |
| **Payment** | Clean | Committed | Deployed | None |
| **Frontend Lazy Loading** | Implemented | Committed | Deployed | Retain |
| **Dashboard / Orders Fix** | Implemented | Committed | Deployed | Retain |
| **Database Migrations** | Implemented | Untracked | Deployed | Commit |
| **Integration Tests** | Implemented | Untracked | N/A | Commit |

## 10. Recommended Commit Groups
To safely reconcile history without creating a monolithic commit, the following logical groupings are proposed:
- **Commit Group A**: Backend Observability Implementation (Exception Logs, Middleware, Audit Correlation).
- **Commit Group B**: Backend Inventory Optimizations & Order Pagination.
- **Commit Group C**: Database Migrations & Configuration (Serilog Async).
- **Commit Group D**: Integration & Unit Tests.
- **Commit Group E**: Repository Cleanup (removing FVT2 test cases and scratch files).

## 11. Required Files that MUST be Preserved
- All `src/` modified files.
- All untracked C# classes, models, services, and interfaces in `src/`.
- All untracked database migrations.
- All untracked test files in `tests/`.

## 12. Safe Cleanup Candidates
- `DbCleaner` project (already staged for deletion).
- FVT2 manual test case markdown files (staged for deletion).
- Untracked artifacts (`.zip`, `.cjs`, `temp_*.ts`).

## 13. Risks
- Deleting the untracked backend files or migrations would irreversibly sever the codebase's parity with the production deployment, requiring massive reverse-engineering to reconstruct the lost code.
- Blindly committing all files (`git commit -a`) would lump clean backend features together with scratch test artifacts and FVT2 deletion.

## FINAL CLASSIFICATION
**READY FOR CONTROLLED CLEANUP**
