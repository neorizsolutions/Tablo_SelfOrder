# Phase 21C — Production Source Reconciliation (Commit Group Audit)

## 1. Production Source Reconciliation
The repository contains uncommitted source code representing features, schema migrations, and performance optimizations that are already active in the production environment. These changes must be meticulously staged into distinct, logical groups to reconstruct a clean Git history matching production without staging generated artifacts or accidental deletions.

## 2. Group A — Observability
**Purpose:** Implementation of Exception Logs, Correlation IDs, and CloudWatch logging.
- `src/Tablo.Application/PlatformAdmin/ExceptionLogModels.cs` (Untracked) - New Exception Logs DTOs.
- `src/Tablo.Application/PlatformAdmin/IExceptionLogService.cs` (Untracked) - New Exception Logs interface.
- `src/Tablo.Infrastructure/Services/Logging/` (Untracked) - CloudWatch & Serilog implementations.
- `src/Tablo.Api/Middleware/ExceptionHandlingMiddleware.cs` (Modified) - Correlation ID injection & enrichment.
- `src/Tablo.Application/PlatformAdmin/AuditLogModels.cs` (Modified) - Added CorrelationId property.
- `src/Tablo.Application/PlatformAdmin/AuditLogService.cs` (Modified) - CorrelationId handling.
- `src/Tablo.Domain/Entities/AuditLog.cs` (Modified) - Entity update for CorrelationId.
- `src/Tablo.Api/Controllers/v1/PlatformAdminController.cs` (Modified) - Exception Logs API endpoint.

## 3. Group B — Performance / Order Pagination
**Purpose:** N+1 query elimination, S3 presigned URL caching, and Order pagination.
- `src/Tablo.Application/Services/OrderService.cs` (Modified) - N+1 fix and pagination logic.
- `src/Tablo.Application/Services/MenuService.cs` (Modified) - Query optimizations.
- `src/Tablo.Application/Services/ReportsService.cs` (Modified) - Projection optimizations.
- `src/Tablo.Api/Controllers/v1/OrdersController.cs` (Modified) - Order pagination endpoint update.
- `src/Tablo.Application/Common/Interfaces/IOrderService.cs` (Modified) - Pagination interface update.
- `src/Tablo.Infrastructure/Services/Storage/S3StorageService.cs` (Modified) - Added `IMemoryCache` for S3 URLs.
- `src/Tablo.Infrastructure/Persistence/Configurations/StockReservationConfiguration.cs` (Untracked) - EF Core configuration for composite index.

## 4. Group C — Migrations & Configuration
**Purpose:** Schema updates underlying Groups A & B, and production configuration.
- `src/Tablo.Infrastructure/Migrations/20260924084323_AddStockReservationCompositeIndex.cs` & `.Designer.cs` (Untracked)
  - *Purpose*: Adds a composite index on `(MenuItemId, ExpiresAtUtc)` for inventory query performance.
  - *Production State*: Schema is applied in production. Not in Git history. Untracked locally. MUST be committed.
- `src/Tablo.Infrastructure/Migrations/20260924133332_AddAuditLogCorrelationId.cs` & `.Designer.cs` (Untracked)
  - *Purpose*: Adds the `CorrelationId` column to the `AuditLogs` table.
  - *Production State*: Schema is applied in production. Not in Git history. Untracked locally. MUST be committed.
- `src/Tablo.Infrastructure/Migrations/ApplicationDbContextModelSnapshot.cs` (Modified) - Updated snapshot for the above migrations.
- `src/Tablo.Infrastructure/Persistence/ApplicationDbContext.cs` (Modified) - Context update.
- `src/Tablo.Api/appsettings.Production.json` (Modified) - *Appsettings Check*: Modifies Serilog by wrapping the `File` sink in an `Async` block for performance. Contains NO NEW SECRETS and NO accidental local settings. Belongs in Group C.
- `public-endpoint.json` (Modified), `containers.json` (Modified), `containers.template.json` (Untracked) - Deployment specs.

## 5. Group D — Tests
**Purpose:** Unit and Integration tests for the new uncommitted features.
- `tests/Tablo.IntegrationTests/Orders/OrderPaginationTests.cs` (Untracked) - Covers Group B (Orders Pagination). Belongs in production test suite.
- `tests/Tablo.IntegrationTests/ReportsIntegrationTests.cs` (Untracked) - Covers Group B (Reports). Belongs in production test suite.
- `tests/Tablo.UnitTests/ReportsServiceUnitTests.cs` (Untracked) - Covers Group B (Reports).
- `tests/Tablo.UnitTests/Services/` (Untracked) - Various service tests.
- `tests/Tablo.UnitTests/CustomerFlowUnitTests.cs` (Modified)
- `tests/Tablo.UnitTests/Tablo.UnitTests.csproj` (Modified)
- *All are valuable, non-duplicate testing evidence for the recent backend changes and should be committed.*

## 6. Group E — Cleanup Candidates
**Purpose:** Obsolete, temporary, or scratch files that should be handled separately from feature code.
- `temp_old_api.ts`, `temp_old_orders.tsx` (Untracked backup files)
- `frontend/tablo-web/qa_phase20g2_crash_fix.cjs` (Untracked temp QA script)
- `frontend/tablo-web/tablo-web-dist.zip` (Untracked generated build artifact)
- `src/DbCleaner/` (Deleted project)
- `src/Tablo.Domain/Enums/BillingInterval.cs` (Deleted unused enum)
- `frontend/tablo-web/src/App.css` (Deleted unused stylesheet)
- `TABLO_FVT2_Manual_Test_Cases/*` (Deleted manual tests, recommend moving to archive rather than deleting)
- `docs/database-setup.md`, `docs/development-setup.md`, `docs/local_s3_verification_report.md` (Deleted obsolete docs)
- *Confirmation*: None of the backend features in Groups A-D depend on any of these files.

## 7. Files That Must Never Be Deleted
- Any of the `.cs` files in Groups A, B, and C. Deleting these severs the codebase's parity with the live production deployment.

## 8. Files That Must Not Be Committed
- `frontend/tablo-web/tablo-web-dist.zip`
- `frontend/tablo-web/qa_phase20g2_crash_fix.cjs`
- `temp_old_api.ts`, `temp_old_orders.tsx`

## 9. Dependencies Between Groups
- **Group A & B depend on Group C**: The C# model changes and performance queries require the underlying database schema migrations (CorrelationId column and Composite Index) to function correctly.
- **Shared Files**: `Program.cs`, `DependencyInjection.cs`, `Tablo.Api.csproj`, and `Tablo.Application.csproj` are modified and likely contain overlapping registrations for both Group A (Observability services) and Group B (Caching). These shared files must be committed across the groups or in a unifying commit.

## 10. Recommended Commit Order
1. **Group C**: Commit the migrations, DbContext snapshot, and configuration first to establish the foundation.
2. **Group B**: Commit the performance optimizations and order pagination (which depend on the new index).
3. **Group A**: Commit the observability framework (which depends on the new CorrelationId column).
4. **Group D**: Commit the corresponding tests.
5. **Group E**: Perform cleanup in a final, isolated commit (removing the DbCleaner, FVT2 cases, and discarding scratch artifacts).

## 11. Risks
- Splitting shared files (`Program.cs`, `DependencyInjection.cs`) perfectly between Group A and B may be difficult if the diffs overlap heavily. It may be safer to combine Groups A, B, and C into a single "Phase 20 Backend Synchronization" commit to guarantee the build doesn't break at intermediate commits.

## FINAL CLASSIFICATION
**READY FOR CONTROLLED GROUP COMMITS**
