# Phase 21A — Final Repository Cleanup Audit

## 1. Repository State
- **Current Branch**: `production`
- **Current HEAD**: `20ff4d4 feat: add platform exception logs UI`
- **Remote**: `origin` (implied by branch context)
- **Modified Files**: 23 files (mostly backend src, infrastructure, unit tests, and configs).
- **Deleted Files**: 68 files (mostly manual test cases, obsolete docs, `DbCleaner`).
- **Untracked Files**: 20 files/directories (mostly new migrations, new backend services/models, scratch files, and temp artifacts).

## 2. Complete Inventory Summary
The repository contains a mixture of production-ready code, uncommitted active backend features, generated build artifacts, temporary scratch scripts, and extensive historical documentation. A comprehensive cleanup is needed to establish a clean baseline without losing recent backend implementations.

## 3. KEEP List
- `src/Tablo.Api/*`, `src/Tablo.Application/*`, `src/Tablo.Infrastructure/*`, `src/Tablo.Domain/*` (Active backend implementation)
- `frontend/tablo-web/src/*` (Active frontend React app)
- `containers.json`, `containers.template.json` (Deployment/AWS ECS specs)
- `public-endpoint.json`
- `tests/*` (Active test suites)
- `src/Tablo.Application/PlatformAdmin/ExceptionLogModels.cs` (Untracked backend implementation)
- `src/Tablo.Application/PlatformAdmin/IExceptionLogService.cs` (Untracked backend implementation)
- `src/Tablo.Infrastructure/Migrations/*` (Tracked and untracked database migrations)
- `src/Tablo.Infrastructure/Services/Logging/*`
- `src/Tablo.Infrastructure/Persistence/Configurations/StockReservationConfiguration.cs`

## 4. ARCHIVE List
- `TABLO_FVT2_Manual_Test_Cases/*` (Currently staged for deletion; should be archived as historical evidence)
- `docs/archive/*`
- `docs/setup/*`
- `docs/testing/*` (Including this report and previous phase reports)
- `docs/local_s3_verification_report.md`
- `docs/database-setup.md`, `docs/development-setup.md`

## 5. DELETE Candidates
- `frontend/tablo-web/qa_phase20g2_crash_fix.cjs` (Reason: Temporary QA scratch script. Untracked. Impact: None. Confidence: High)
- `frontend/tablo-web/tablo-web-dist.zip` (Reason: Generated artifact. Untracked. Impact: None. Confidence: High)
- `temp_old_api.ts` (Reason: Scratch/backup file. Untracked. Impact: None. Confidence: High)
- `temp_old_orders.tsx` (Reason: Scratch/backup file. Untracked. Impact: None. Confidence: High)
- `src/DbCleaner/` (Reason: Obsolete utility, already staged for deletion. Impact: None. Confidence: High)
- `src/Tablo.Domain/Enums/BillingInterval.cs` (Reason: Unused enum, already staged for deletion. Impact: None. Confidence: High)
- `frontend/tablo-web/src/App.css` (Reason: Unused stylesheet, already staged for deletion. Impact: None. Confidence: High)

## 6. REVIEW List
- Uncommitted modifications to `appsettings.Production.json` (Verify if containing unencrypted secrets or configuration drift).
- Modified backend services (`MenuService.cs`, `OrderService.cs`, etc.): ensure they correspond to the correct deployed backend version.
- Integration tests in `tests/Tablo.IntegrationTests/*` (Untracked, need to verify if they should be committed or discarded).

## 7. Sensitive-File Findings
- `src/Tablo.Api/appsettings.Production.json` (Modified): Likely contains AWS S3 credentials, database connection strings, or JWT secrets. *Tracked file in history. Must verify it is not committing plaintext secrets.*
- `frontend/tablo-web/qa_phase20g2_crash_fix.cjs` (Untracked): Could contain test credentials. Safe to remove.
- `.env` files (if present, though none explicitly listed in short status).

## 8. Generated-Artifact Findings
- `frontend/tablo-web/tablo-web-dist.zip`
- Typical `dist/` and `bin/`/`obj/` directories (Ignored by Git but exist on disk).

## 9. Git Tracking Findings
- Suspicious untracked files like `temp_old_api.ts`, `temp_old_orders.tsx`, and `qa_phase20g2_crash_fix.cjs` clearly indicate manual patching/backup operations that were never cleaned up.
- `ExceptionLogModels.cs` and migrations are untracked despite the backend being supposedly deployed, indicating a disconnect between the local working tree and what was deployed/committed remotely, or a pending commit.

## 10. Production-Critical Files
**Backend:**
- `src/Tablo.Api/Program.cs` (Runtime)
- `src/Tablo.Infrastructure/Persistence/ApplicationDbContext.cs` & Migrations
- Active controllers and services (`OrdersController`, `ExceptionHandlingMiddleware`, etc.)

**Frontend:**
- `AppRouter.tsx`
- Feature pages (`PlatformExceptionLogsPage.tsx`, `OrdersListPage.tsx`, `ScannerPage.tsx`, etc.)
- API clients (`services/api.ts`)

**AWS:**
- `containers.json`, `containers.template.json`

## 11. Risks
- Committing the current working tree wholesale (`git add .`) would inadvertently commit scratch files (`temp_old_api.ts`), test output zips (`tablo-web-dist.zip`), and potentially sensitive configurations (`appsettings.Production.json`).
- Deleting untracked files blindly (`git clean -fd`) would destroy uncommitted backend features (`ExceptionLogModels.cs`) and migrations.

## 12. Recommended Cleanup Order
1. Discard or safely remove temporary/scratch files (`temp_old_*`, `qa_*.cjs`, `*.zip`).
2. Move historical test cases and obsolete docs into a structured `docs/archive/` folder.
3. Review and commit the untracked/modified backend implementation files (Migrations, Services, Models) as a separate cohesive feature commit.
4. Verify `appsettings.Production.json` for secrets before staging.
5. Finalize deletion of `DbCleaner` and unused enums.

## FINAL CLASSIFICATION
**READY FOR CONTROLLED CLEANUP**
