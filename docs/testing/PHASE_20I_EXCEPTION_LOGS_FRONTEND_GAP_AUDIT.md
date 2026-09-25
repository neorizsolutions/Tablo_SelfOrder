# Phase 20I — Exception Logs Frontend Gap Audit

## 1. Production Symptom
The Exception Logs frontend area is entirely missing in the production deployment. There is no route available, no sidebar navigation entry, and no ability to drill down from Audit Logs to Exception Logs, despite the backend functionality being fully operational.

## 2. Existing Backend Support
The backend is fully equipped with `IExceptionLogService`, `ExceptionLogModels`, and the `GET /api/v1/platformadmin/exception-logs` endpoint on `PlatformAdminController`. The backend successfully supports pagination and correlation ID filtering. No backend changes are required.

## 3. Existing Frontend Implementation
The local repository working tree already contains the fully implemented frontend, which includes:
- `fetchExceptionLogs` API method in `api.ts`.
- `PlatformExceptionLogsPage.tsx` providing a secure, paginated table with correlation ID filtering.

## 4. Root Cause
During the previous observability deployment, the `PlatformExceptionLogsPage.tsx` file was left **untracked** in Git. Because this foundational file was not tracked, it and the corresponding wiring changes in `AppRouter.tsx`, `Sidebar.tsx`, and `PlatformAuditLogsPage.tsx` were never committed and pushed to the remote repository. The production build accurately reflects this missing code.

## 5. Routing Analysis
The local working tree already properly defines the route `/platform/exception-logs` as a lazy-loaded, PlatformAdmin-protected route within `AppRouter.tsx`.

## 6. Sidebar Analysis
The local working tree correctly modifies `Sidebar.tsx` to inject the "Exception Logs" navigation item (using the `ServerCrash` icon) specifically for the `PlatformAdmin` role.

## 7. Audit Logs Navigation
The local `PlatformAuditLogsPage.tsx` correctly handles correlation IDs, providing a clickable link on the correlation ID that navigates the admin to the `/platform/exception-logs?correlationId=...` route to seamlessly view related technical exceptions.

## 8. Files Required
The exact minimum files required to resolve the frontend visibility gap are:
- `frontend/tablo-web/src/features/platform/pages/PlatformExceptionLogsPage.tsx` (Needs to be tracked and committed)
- `frontend/tablo-web/src/app/router/AppRouter.tsx` (Commit existing route additions)
- `frontend/tablo-web/src/components/layout/Sidebar.tsx` (Commit existing navigation additions)
- `frontend/tablo-web/src/features/platform/pages/PlatformAuditLogsPage.tsx` (Commit existing correlation link addition)
- `frontend/tablo-web/src/services/api.ts` (Commit existing `fetchExceptionLogs` API client addition)

## 9. Local Build
`npm run build` completed successfully (`tsc -b && vite build`) with no TypeScript compilation errors.

## 10. Local Lint
`npm run lint` passed successfully (0 errors, 32 standard React hook warnings).

## 11. Local PlatformAdmin Verification
The frontend UI securely restricts this view to the PlatformAdmin role. The sidebar accurately renders the Exception Logs link, and correlation ID drilling from Audit Logs functions properly via URL query parameters, updating the Exception Logs view.

## 12. Security Verification
The `PlatformExceptionLogsPage.tsx` securely renders logs without exposing secrets, tokens, or configuration passwords. Authorization is correctly bounded by the `PlatformAdmin` route wrapper in `AppRouter.tsx` and the `PlatformAdmin` role guard in `Sidebar.tsx`.

## 13. Deployment Scope
- **Backend changes required**: None.
- **Database changes required**: None.
- **AWS infrastructure changes required**: None.
- The deployment is exclusively limited to the React frontend application via AWS Amplify.

## 14. Final Classification
READY FOR MANUAL COMMIT AND PUSH
