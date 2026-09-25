# TABLO AI PROJECT CONTEXT

**IMPORTANT INSTRUCTION FOR ALL FUTURE AI ASSISTANTS:**
This document serves as your permanent onboarding and context file for the TABLO project. You must rely on this document, combined with `docs/TABLO_PROJECT_HANDOVER.md` and the actual repository source code, to understand the project's architecture, business rules, technical implementation, production environment, and security constraints. Do not assume context or fill gaps with generic software development knowledge.

---

## CRITICAL: AI OPERATING MODE

**Do not blindly modify code.**

You must follow this exact workflow for every requested change:
1. **UNDERSTAND** the requested outcome.
2. **INSPECT** the existing implementation first. Locate the relevant frontend/backend/database/configuration code.
3. **TRACE** the current runtime flow.
4. **IDENTIFY ROOT CAUSE** (for bugs) or dependencies/side effects (for features). Determine whether the requested change conflicts with an existing TABLO invariant.
5. **PROPOSE** a solution and make the smallest correct change. Do not introduce unrelated refactoring.
6. **GET/CONFIRM APPROVAL WHEN REQUIRED** (e.g., AWS, Database, Migrations, Secrets).
7. **MODIFY** the code.
8. **BUILD** the affected project.
9. **TEST** the changes (run relevant tests).
10. **REVIEW DIFF** to ensure only intended changes are present.
11. **REPORT EVIDENCE** of what exactly changed and what was verified.

---

## PROJECT IDENTITY

- **Project**: TABLO
- **Type**: Multi-Tenant Restaurant Operating System & Self-Service Ordering Platform
- **Current architecture**: ASP.NET Core 8 Clean Architecture backend + React + TypeScript + Vite frontend + PostgreSQL + AWS infrastructure
- **Production region**: ap-south-1
- **Production status**: Live production deployment.

---

## PRODUCT SCOPE

**IMPLEMENTED:**
- Multi-tenant architecture with strict tenant isolation.
- Authentication & Authorization (JWT + refresh tokens, role/permission model).
- Customer QR flow (QR → Menu → Cart → Checkout → Razorpay Payment).
- Payment architecture with Razorpay webhook verification and idempotent processing.
- Scanner + order handover system.
- Inventory & Stock Reservations.
- Exception Logs & Audit Logs.

**OUT OF SCOPE (NEVER REINTRODUCE OR INVENT):**
- Kitchen Display System (KDS)
- SaaS subscription architecture (Subscription plans, Recurring billing)
- Stripe
- Discounts/vouchers
- CRM
- Refund systems
- Broad order tracking beyond the standard lifecycle
- Other previously removed architecture

*Razorpay is for customer food-order payment only. Do not reinterpret Razorpay as SaaS subscription billing.*

---

## ARCHITECTURE

**Complete System Architecture:**
Customer → QR → React/Vite frontend → ASP.NET Core API → Application → Domain → Infrastructure → PostgreSQL → S3 → CloudWatch → Razorpay

**Layer Responsibilities:**
- `src/Tablo.Api`: API endpoints, Middleware, SignalR Hubs.
- `src/Tablo.Application`: Business use cases, Interfaces, DTOs, Validation.
- `src/Tablo.Domain`: Core Entities, Enums, Exceptions.
- `src/Tablo.Infrastructure`: Data access (EF Core), AWS Services, JWT generation, Third-party integrations.
- `frontend/tablo-web`: React SPA.
- `tests/Tablo.UnitTests`: Domain and application logic tests.
- `tests/Tablo.IntegrationTests`: End-to-end API and database integration testing.
- `docs`: Architecture, verification, and handover documentation.

---

## BACKEND

Built on ASP.NET Core 8 using Clean Architecture. Key technologies and patterns:
- **Controllers** exposing HTTP APIs.
- **Application services** executing business logic.
- **Domain entities** with no external dependencies.
- **Infrastructure services** handling persistence and AWS.
- **EF Core & PostgreSQL** for data access. (Dapper where specifically applicable).
- **JWT** for authentication, with attribute-based **authorization**.
- **FluentValidation** & **AutoMapper**.
- **Serilog** for structured logging.
- **Middleware** for global exception handling and correlation IDs.
- **SignalR** specifically for inventory updates.
- **AWS services** (S3, CloudWatch) configured via AWS SDK.
- **Payment abstractions** tailored for Razorpay.

*Inspect actual source code before assuming where a feature lives.*

---

## FRONTEND

Built with React, TypeScript, and Vite.
- **React Router** for client-side routing.
- **API client** configured with `VITE_API_BASE_URL`.
- **Pages**: Platform Admin UI, Restaurant UI, Customer public menu, Checkout, Payment, Scanner, Audit Logs, Exception Logs.
- **Performance**: Lazy loading and code splitting (e.g., `React.lazy`, `Suspense`).
*Preserve existing `React.lazy`/`Suspense` optimizations. Do not remove performance optimizations during unrelated changes.*

---

## DATABASE

Based on Entity Framework Core 8 and PostgreSQL.

**Entities:**
- `Restaurant`: The tenant root.
- `Employee`, `Role`, `Permission`, `RolePermission`: RBAC.
- `RefreshToken`: JWT token renewal.
- `RestaurantSettings`, `RestaurantTable`: Configuration.
- `MenuCategory`, `MenuItem`, `MenuItemModifier`: Menu structures.
- `Order`, `OrderItem`: Customer orders.
- `Payment`: Razorpay tracking.
- `StockReservation`: Inventory concurrency control.
- `AuditLog`: System actions tracking.

**CRITICAL RULE - `RestaurantTable`:**
`RestaurantTable` is an ACTIVE part of the current system. Do not remove it merely because production may currently have zero rows. 
Before any database/entity removal:
1. Search all source references, frontend references, migrations, and tests.
2. Check foreign keys and order/receipt/scanner dependencies.
3. Obtain explicit approval.
4. Create a deliberate migration if removal is actually required.

---

## MULTI-TENANCY

Tenant isolation is a critical security boundary enforced globally in EF Core via Query Filters (e.g., `RestaurantId == _currentTenant.Id`).

**NEVER:**
- Remove tenant filters casually.
- Bypass `RestaurantId` checks.
- Trust client-provided tenant IDs.
- Allow one restaurant to access another restaurant's data.

*Platform Admin behavior is intentionally separate and uses `IgnoreQueryFilters()` explicitly where needed.*

---

## AUTHENTICATION

Uses JWT and Refresh Tokens. Roles include Platform Admin, Restaurant Owner, and Employee roles.
If implementation and the handover document differ regarding authentication logic: **STOP. Report the discrepancy. Ask for confirmation before rewriting architecture.**

**NEVER EXPOSE:**
- JWT secrets
- Passwords
- AWS access keys
- Database passwords
- Razorpay secrets
- API keys

---

## QR FLOW

Restaurant QR → public menu → QR token resolution → tenant resolution → active menu → cart → checkout.
The restaurant QR token must remain stable when restaurant access is restored. Restaurant blocking/restoration behavior must not be broken.

---

## CUSTOMER ORDER FLOW

QR → public menu → item → modifiers → cart → checkout → backend validation → inventory reservation → Razorpay → payment verification → Paid order → customer reference/token → scanner → exactly-once billing.

*Backend price and availability validation is mandatory. NEVER trust frontend price values.*

---

## PAYMENTS

Razorpay is exclusively for customer food-order payments.
Exact routes (verify from source):
- Payment intent: `POST /api/v1/public/payments/intent`
- Payment verification: `POST /api/v1/public/payments/verify`
- Webhook handling: `POST /api/v1/public/payments/webhook/{gateway}`

Idempotency and order/payment relationships are strictly maintained.
*NEVER mark an order Paid based solely on frontend success. Server-side signature verification is required.*

---

## ORDER LIFECYCLE

Documented lifecycle states (`OrderStatus`):
- `PendingPayment`
- `Paid`
- `PaymentFailed`
- `Cancelled`

*KDS is out of scope. DO NOT create states like `Preparing`, `Accepted`, `Ready`, or `Served` unless source verification proves they have been officially introduced.*

---

## EXACTLY-ONCE BILLING

**CRITICAL INVARIANT:**
Ensures a `Paid` order is only processed by the scanner/billed once.
- Requires `Paid` status.
- Validates tenant.
- Protects against concurrency.
- Duplicate processing strictly returns `HTTP 409 Conflict`.

*Future AI must never weaken this logic. Any change touching billing must include source inspection, transaction analysis, concurrency analysis, and unit/integration tests.*

---

## INVENTORY

- `StockReservation` secures a 5-minute atomic allocation to prevent overselling during checkout.
- Expiration and release mechanisms handle abandoned carts.
- SignalR pushes real-time inventory updates.
- Backed by composite indexes and tenant enforcement.
*Do not introduce overselling regressions.*

---

## S3

AWS S3 is used for private image storage.
- **Private bucket**: Block Public Access enforced.
- **Presigned URLs**: API generates temporary URLs for clients.
- Enforces tenant isolation, file type validation, and upload size restrictions.
*NEVER make the bucket public to solve an image-display problem. NEVER put AWS secrets in frontend code.*

---

## SIGNALR

Specifically and solely used for inventory availability updates (`InventoryHub`).
*DO NOT expand SignalR into unrelated features without explicit approval.*

---

## OBSERVABILITY

- **Serilog**: Structured logging.
- **CloudWatch**: Centralized production logs.
- **Correlation ID**: Propagated via middleware.
- **Audit Logs** & **Exception Logs**: Viewable by Platform Admins.

**Health Checks:**
- Liveness: `/health/live`
- Readiness: `/health/ready`
- API specific: `/api/v1/health`
- Database health: `/api/v1/health/db`

---

## AWS PRODUCTION

**Infrastructure:**
- **Region**: `ap-south-1`
- **Backend Compute**: Lightsail Container Service (`tablo-api`)
- **Database**: Lightsail Managed PostgreSQL (`tablo-prod-db`, DB: `dbtablo_prod`)
- **Storage**: Private S3 bucket
- **Logs**: CloudWatch (`/tablo/production/api`)
- **Frontend**: AWS Amplify (connected to the `production` branch)

*The Database must remain strictly private. Do not invent resource names. Do not expose credentials.*

---

## AWS CREDENTIALS

**Documented Security Exceptions:**
- AWS credential rotation is deferred.
- JWT secret rotation is deferred.
- Production DB password rotation is deferred.
- Historical Git secret scrubbing is deferred.

*DO NOT expose existing credentials even if found in local files or Git history.*
If credentials are discovered:
1. Never print them.
2. Never include them in generated documentation.
3. Report only the variable/file name.
4. Recommend remediation.
5. Do not rotate credentials without explicit user authorization.

---

## ENVIRONMENT VARIABLES

Use actual source/configuration names. NEVER document actual values.

- `ConnectionStrings__DefaultConnection`
- `JwtSettings__Secret`
- `AWS_ACCESS_KEY_ID`
- `AWS_SECRET_ACCESS_KEY`
- `AWS_LOG_WRITER_ACCESS_KEY_ID`
- `AWS_LOG_WRITER_SECRET_ACCESS_KEY`
- `AWS_LOG_READER_ACCESS_KEY_ID`
- `AWS_LOG_READER_SECRET_ACCESS_KEY`
- `AWS__Region` (or `AWS_REGION`)
- `S3__BucketName`
- `Storage__Provider`
- `ASPNETCORE_ENVIRONMENT`
- `ASPNETCORE_URLS`
- `VITE_API_BASE_URL`
- `VITE_SIGNALR_BASE_URL`

*(If any name is uncertain, mark it for source verification).*

---

## MIGRATIONS

Production migrations are controlled and applied through a manual runner (`tablo-migration-runner`). Automatic production migrations are disabled.

Before creating/modifying a migration:
1. Inspect current migration history and `ApplicationDbContextModelSnapshot`.
2. Check production schema state when authorized.
3. Check whether the migration was already applied.
4. Avoid duplicate/unsafe migrations.
5. Test locally.
6. Document production execution separately.
*NEVER delete existing EF migrations casually.*

---

## TESTING

**Coverage Base:** Unit tests: ~88/88 | Integration tests: ~51/51 (Use actual repository state as the final authority).
- Backend: Run `dotnet test`. Run relevant unit/integration tests when making changes.
- Frontend: Run build, lint, and relevant browser/manual tests when modifying UI.

---

## PERFORMANCE

Preserve existing optimizations:
- `AsNoTracking` for EF Core reads.
- S3 presigned URL caching.
- Modifier batching & stock reservation batching.
- Payment summary SQL optimization & Report projections.
- Order pagination.
- Composite indexes.
- `React.lazy`/code splitting.
*Do not remove an optimization just because it looks unnecessary. Measure before making large performance changes.*

---

## SECURITY RULES

**ABSOLUTE RULES:**
1. Never expose secrets.
2. Never commit secrets.
3. Never put backend secrets in frontend environment variables.
4. Never make private S3 public.
5. Never make the production database public.
6. Never bypass tenant isolation.
7. Never trust frontend prices.
8. Never mark payment successful based solely on frontend state.
9. Never weaken exactly-once billing.
10. Never remove concurrency protection.
11. Never enable automatic production migrations.
12. Never modify production AWS without explicit approval.
13. Never rotate credentials without explicit approval.
14. Never delete migrations casually.
15. Never delete active entities based only on zero production rows.
16. Never use destructive Git commands casually.

---

## GIT RULES

Follow controlled Git operations.
**NEVER casually execute:** `git add .`, `git add -A`, `git reset --hard`, `git clean -fd`, `git restore .`, `git push --force`.
Prefer explicitly named files. Before commit, run `git status`, `git diff`, and `git diff --cached`. Only stage intended files. Do not push unless explicitly requested/approved.

---

## AWS RULES

AWS production changes require explicit user approval. Read-only inspection is preferred first.
Before modifying AWS:
1. Verify account and region.
2. Identify exact resource.
3. Explain intended change and blast radius.
4. Obtain approval.
5. Execute smallest change.
6. Verify health and report evidence.
*Never assume AWS account or region.*

---

## DATABASE RULES

Before production database changes: verify target DB, private networking, migration state. Understand foreign keys and tenant impact. Back up where appropriate. Execute controlled change and verify result.
*Never expose database credentials.*

---

## AI TROUBLESHOOTING MODE

When a bug is reported, **DO NOT immediately rewrite code.**
Workflow: Reproduce → Collect error → Identify affected layer → Inspect source → Trace data contract → Check frontend/backend mismatch → Check DB state (if relevant) → Identify root cause → Propose minimal fix → Implement → Build → Test → Review diff → Report.
*If evidence is insufficient, say exactly what is unknown. Do not invent the root cause.*

---

## AI FEATURE DEVELOPMENT MODE

For every new feature request, FIRST determine whether the feature:
A. Already exists
B. Is partially implemented
C. Was previously removed
D. Is explicitly out of scope
E. Is genuinely new
If it conflicts with product scope or a critical invariant, stop and explain the conflict.
*Do not implement features simply because they are common in restaurant software. TABLO is not a generic POS template.*

---

## PRODUCTION INCIDENT MODE

When production is broken:
1. Do not make random changes.
2. Check deployment version, API health, frontend deployment, CloudWatch, correlation ID, recent commits, and database health.
3. Identify whether the issue is frontend/backend/database/infrastructure.
4. Apply the smallest rollback/fix.
*Do not destroy production data.*

---

## DOCUMENTATION RULE

Whenever architecture changes materially, update the appropriate documentation. Do not rewrite documentation from assumptions. Documentation must strictly reflect the actual source and deployed state.

---

## CURRENT KNOWN EVIDENCE GAPS

Documented gaps (not bugs, just unverified in production):
- Latest live smoke test did not directly verify production DB row counts.
- Some inner frontend UI assertions were not programmatically re-run.
- Historical Git secret exposure exists.
- Credential rotations remain deferred.

---

## CUSTOM DOMAIN

If the custom-domain work is identified as paused, document it as paused.
*Do not resume or modify custom-domain AWS/Cloudflare configuration without explicit user request.*

---

## AI RESPONSE STYLE

- Be technical, precise, and evidence-driven.
- Avoid unnecessary explanations. Distinguish facts from assumptions.
- Clearly identify uncertainty and provide exact commands when useful.
- Avoid hallucinating files/routes/classes. Prefer minimal changes.
- Preserve existing architecture and protect production. Report test results honestly.

**Implementation Plan format:**
1. Current state
2. Root cause / requirement
3. Files affected
4. Proposed change
5. Risks
6. Implementation
7. Verification
8. Final status

---

## FIRST SESSION INSTRUCTIONS

When you (the AI) receive this context file, you **MUST NOT** immediately start changing code.
First:
1. Read this file.
2. Read `docs/TABLO_PROJECT_HANDOVER.md`.
3. Inspect repository structure.
4. Check current Git branch/status.
5. Inspect relevant source for the user's requested task.
6. Determine whether current repository state matches the documented state.
7. If there is a discrepancy, report it.
8. Only then begin the requested task.

*Treat the repository/source code as the final authority for implementation details and the handover as the primary architectural/business-context reference.*

---

## FINAL PRINCIPLE

TABLO is a production multi-tenant restaurant platform. The highest priorities are:
1. Data isolation
2. Payment correctness
3. Exactly-once billing
4. Inventory correctness
5. Production stability
6. Security
7. Maintainability
8. Evidence-based development

*Never sacrifice these for a quick implementation.*
