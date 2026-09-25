# TABLO — Complete Project Handover

- **Project name**: TABLO
- **Project type**: Multi-Tenant Restaurant Operating System & Self-Service Ordering Platform
- **Current architecture**: Clean Architecture Backend (ASP.NET Core) + React SPA Frontend
- **Technology stack**: .NET 8, React, TypeScript, Vite, PostgreSQL, EF Core 8, Serilog, SignalR, AWS (S3, CloudWatch, Lightsail)
- **Documentation date**: 2026-09-25
- **Current production status**: Deployed to production on AWS (Lightsail Container, Managed PostgreSQL, S3, CloudWatch).
- **Intended audience**: New developers or technical team members onboarding to the project.
- **Document purpose**: Serve as the authoritative source of truth for the project's current architecture, workflows, known issues, and deployment procedures.

## 4. WHAT IS TABLO?

TABLO is a multi-tenant SaaS platform built for restaurant operations and self-service QSR (Quick Service Restaurant) workflows. 

**The Business Problem:**
Restaurants often struggle with slow order taking, inaccurate menus, and the overhead of maintaining dedicated point-of-sale hardware. Customers want to order from their tables instantly without waiting for a waiter.

**What TABLO Provides:**
TABLO solves this by offering a QR-based ordering system.
- **Customer Experience:** Customers scan a QR code at their table to view the restaurant's live menu, place orders, and pay instantly via their mobile devices.
- **Restaurant Operational Experience:** Restaurant staff manage menus, track orders, process bills, and manage inventory seamlessly.
- **Platform Administration:** Platform owners can onboard and oversee multiple restaurant tenants safely and securely.

## 5. PRODUCT SCOPE

**IMPLEMENTED**
- Multi-tenant architecture with strict tenant isolation.
- Authentication & Authorization (JWT + refresh tokens, role/permission model).
- Customer QR flow (QR → Menu → Cart → Checkout → Razorpay Payment).
- Payment architecture with Razorpay webhook verification and idempotent processing.
- Scanner + order handover system.
- Inventory & Stock Reservations.
- Exception Logs & Audit Logs.

**NOT IMPLEMENTED / OUT OF SCOPE**
- Kitchen Display System (KDS)
- SaaS subscription billing
- Subscription plans
- Recurring billing
- Stripe
- Discounts/vouchers
- CRM
- Broad order tracking beyond the standard lifecycle
- Refunds

## 6. COMPLETE SYSTEM ARCHITECTURE

```mermaid
graph TD
    Customer[Customer Phone] -->|Scans| QR[QR Code]
    QR -->|Navigates to| Frontend[React/Vite Frontend]
    Frontend -->|API Requests| API[ASP.NET Core Web API]
    API --> AppLayer[Application Layer]
    AppLayer --> Domain[Domain Layer]
    AppLayer --> Infrastructure[Infrastructure Layer]
    
    Infrastructure --> DB[(PostgreSQL)]
    Infrastructure --> S3[AWS S3 - Images]
    Infrastructure --> CW[AWS CloudWatch - Logs]
    Infrastructure --> RP[Razorpay API]
```

## 7. REPOSITORY STRUCTURE

TABLO/
├── src/
│   ├── Tablo.Api/               # API endpoints, Middleware, Hubs (SignalR)
│   ├── Tablo.Application/       # Business use cases, Interfaces, DTOs
│   ├── Tablo.Domain/            # Entities, Enums, Exceptions
│   └── Tablo.Infrastructure/    # DbContext, Repositories, AWS Services, JWT
├── frontend/
│   └── tablo-web/               # React + TS + Vite SPA
├── tests/
│   ├── Tablo.UnitTests/         # Domain/App logic testing
│   └── Tablo.IntegrationTests/  # API and DB integration tests
├── docs/                        # Architecture and verification docs
├── .env.template                # Backend environment variable template
└── README.md

## 8. BACKEND ARCHITECTURE

Built with **ASP.NET Core 8** using **Clean Architecture**:
- **Domain Layer**: Contains Entities (`Restaurant`, `Order`, `Payment`, etc.), Enums, and domain exceptions. No external dependencies.
- **Application Layer**: Contains business logic, interfaces, and DTOs.
- **Infrastructure Layer**: Implements interfaces (e.g., `ApplicationDbContext` for EF Core, `S3StorageService`, `JwtProvider`).
- **API Layer**: Exposes HTTP endpoints via Controllers. Sets up Middleware (Exception Handling, Serilog logging).

**Request Flow:**
HTTP request → Middleware → Controller → Application Service → Domain/Repository → EF Core (PostgreSQL) → Response.

## 9. FRONTEND ARCHITECTURE

Built with **React + TypeScript + Vite**.
- **Routing**: Client-side routing.
- **API Client**: Configured to communicate with `VITE_API_BASE_URL`.
- **State Management & UI**: Modular component architecture.
- **Pages**: Platform Admin UI, Restaurant Owner UI, Customer Public Menu, Checkout, Payment, Scanner, Exception Logs, Audit Logs.
- **Environment Variables**: `VITE_API_BASE_URL`, `VITE_SIGNALR_BASE_URL`.

## 10. DATABASE ARCHITECTURE

Using **Entity Framework Core 8** and **PostgreSQL**.

**Core Entities & Relationships:**
```mermaid
erDiagram
    Restaurant ||--o{ Employee : "has"
    Restaurant ||--o{ MenuCategory : "has"
    MenuCategory ||--o{ MenuItem : "has"
    MenuItem ||--o{ MenuItemModifier : "has"
    Restaurant ||--o{ Order : "has"
    Order ||--o{ OrderItem : "has"
    Order ||--|| Payment : "has"
```

- `Restaurant`: Tenant root.
- `Employee`: Restaurant staff.
- `Role`, `Permission`, `RolePermission`: RBAC.
- `RefreshToken`: For JWT renewal.
- `RestaurantSettings`, `RestaurantTable`: Configuration.
- `MenuCategory`, `MenuItem`, `MenuItemModifier`: Menu structures.
- `Order`, `OrderItem`: Customer orders.
- `Payment`: Razorpay payment tracking.
- `StockReservation`: Inventory concurrency control.
- `AuditLog`: System actions tracking.

## 11. MULTI-TENANCY / TENANT ISOLATION

Strict tenant isolation is enforced globally in EF Core via Query Filters.
- Most entities implement a tenant filter: `modelBuilder.Entity<Entity>().HasQueryFilter(e => !_currentTenant.IsTenantSet || e.RestaurantId == _currentTenant.Id);`
- `ICurrentTenant` resolves the `RestaurantId` from the authenticated user's JWT.
- Platform Admin actions bypass this filter explicitly via `IgnoreQueryFilters()` to manage all tenants across the platform.

## 12. AUTHENTICATION & AUTHORIZATION

- **JWT Authentication**: Tokens encode user ID, role, and optionally `RestaurantId`.
- **Refresh Tokens**: Saved securely in DB to renew active sessions.
- **Roles**: Platform Admin, Restaurant Owner, Employee roles.
- **Authorization Policies**: Endpoints are decorated with appropriate role/permission requirements (`[Authorize(Roles = "PlatformAdmin")]`).
- Public APIs (e.g., fetching a menu via QR) do not require JWT but require a valid Restaurant QR token/ID.

## 13. RESTAURANT QR FLOW

QR generation creates a token uniquely identifying the restaurant's public menu.
**Flow:**
QR scan → Navigates to public menu route → Resolves Restaurant via QR token → Retrieves active Menu Categories and Items → Customer begins ordering.

## 14. CUSTOMER ORDER FLOW

1. Customer scans QR.
2. Public restaurant menu opens.
3. Customer selects item & modifiers.
4. Cart created & Checkout initiated.
5. Backend validates price/availability.
6. Inventory reservation (5-minute lock).
7. Razorpay payment intent created.
8. Customer completes payment on Razorpay.
9. Backend webhook or verify endpoint validates payment signature.
10. Order becomes `Paid`.
11. Customer receives order reference/token.
12. Counter scanner processes bill.
13. Bill is processed exactly once.

## 15. PAYMENT ARCHITECTURE

- **Razorpay**: Used exclusively for customer food-order payments.
- When an order is placed, a Razorpay order intent is created.
- A Webhook (`POST /api/v1/public/payments/webhook/{gateway}`) and Verification Endpoint (`POST /api/v1/public/payments/verify`) confirm payment success.
- Webhooks transition the `Payment` to `Paid`.

## 16. ORDER LIFECYCLE

Order States (`OrderStatus`):
`PendingPayment` → `Paid`
(or `PaymentFailed`, `Cancelled`).
- Paid orders are processed by the scanner.
- The KDS states are strictly OUT OF SCOPE.

## 17. EXACTLY-ONCE BILL PROCESSING

- Ensures a `Paid` order is only billed once.
- Validates the tenant and the current state.
- Duplicate processing returns HTTP 409 Conflict. This concurrency protection MUST NOT be weakened.

## 18. INVENTORY & STOCK RESERVATIONS

- Uses a 5-minute stock reservation to prevent overselling while a customer completes payment.
- Composite indexes ensure efficient querying of available stock.
- SignalR pushes availability updates via `InventoryHub`.

## 19. S3 IMAGE STORAGE

- AWS S3 bucket for images.
- Bucket is Private (Block Public Access enabled).
- The API generates **Presigned URLs** for clients to view images.
- Images are cached to reduce S3 calls.

## 20. SIGNALR

- Real-time communication via WebSockets.
- Specifically used for Inventory updates (`InventoryHub`).
- Hosted at `VITE_SIGNALR_BASE_URL`.

## 21. OBSERVABILITY

- **Serilog**: Structured logging.
- **Correlation ID**: Passed as `X-Correlation-ID` header via middleware.
- **CloudWatch**: Production logs shipped here.
- **Health Checks**:
  - `/health/live`
  - `/health/ready`
  - `/api/v1/health`
  - `/api/v1/health/db`

## 22. AUDIT LOGS

- Tracks critical system actions.
- Captures Timestamp, RestaurantId, ActorUserId, Action, CorrelationId.

## 23. EXCEPTION LOGS

- ExceptionHandlingMiddleware catches unhandled exceptions.
- Logs to CloudWatch via `AwsCloudWatchExceptionLogService`.
- Viewable via Platform Admin UI (Exception Logs page).

## 24. SECURITY ARCHITECTURE

- JWT for API auth.
- Private PostgreSQL DB (Not publicly accessible).
- Private S3 Bucket (Presigned URLs only).
- AWS IAM least privilege model.
- CORS strictly enforced.

## 25. AWS PRODUCTION ARCHITECTURE

- **Region**: `ap-south-1`
- **Compute**: Lightsail Container Service (`tablo-api`)
- **Database**: Lightsail Managed PostgreSQL (`tablo-prod-db`, v18.6)
- **Storage**: Amazon S3 (Menu images)
- **Logs**: Amazon CloudWatch (`/tablo/production/api`)
- **Frontend**: AWS Amplify (`production` branch)

## 26. PRODUCTION NETWORKING

- Frontend (Amplify) → Public API (Lightsail Container).
- Public API → Private PostgreSQL (VPC Peering/Internal Networking).
- Public API → Private S3 via IAM credentials.
- Public API → CloudWatch via IAM credentials.
- Public API → Razorpay (External HTTPS).

## 27. CURRENT PRODUCTION DEPLOYMENT

The current state is successfully deployed to production.
- API is running in Lightsail Container Service.
- Database is available and private.
- Frontend is deployed via Amplify (connected to the `production` branch).

## 28. LOCAL DEVELOPMENT SETUP

**Prerequisites:**
- .NET 8 SDK
- Node.js & npm
- PostgreSQL (local)

**Steps:**
1. Clone the repository.
2. Setup PostgreSQL database `tablo`.
3. Copy `.env.template` to `.env` and configure secrets locally.
4. Run Backend: `cd src/Tablo.Api && dotnet run`
5. Frontend: configure `.env.local` with API URLs.
6. Run Frontend: `cd frontend/tablo-web && npm install && npm run dev`
7. Seed Platform Admin data on migration (admin@tablo.com) and login.

## 29. ENVIRONMENT VARIABLES

| Variable | Purpose | Required |
|----------|---------|----------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string | Yes |
| `JwtSettings__Secret` | JWT signing key | Yes |
| `AWS_ACCESS_KEY_ID` | AWS SDK Auth (Default) | Yes |
| `AWS_SECRET_ACCESS_KEY` | AWS SDK Auth (Default) | Yes |
| `AWS_LOG_WRITER_ACCESS_KEY_ID` | AWS SDK Auth (CloudWatch Writer) | Yes |
| `AWS_LOG_WRITER_SECRET_ACCESS_KEY`| AWS SDK Auth (CloudWatch Writer) | Yes |
| `AWS_LOG_READER_ACCESS_KEY_ID` | AWS SDK Auth (CloudWatch Reader) | Yes |
| `AWS_LOG_READER_SECRET_ACCESS_KEY`| AWS SDK Auth (CloudWatch Reader) | Yes |
| `AWS__Region` (or `AWS_REGION`) | AWS Region | Yes |
| `S3__BucketName` | S3 bucket for images | Yes |
| `ASPNETCORE_ENVIRONMENT` | ASP.NET Environment | Yes |
| `ASPNETCORE_URLS` | API Host URLs | No |
| `VITE_API_BASE_URL` | Frontend API Target | Yes |
| `VITE_SIGNALR_BASE_URL` | Frontend SignalR Target | Yes |

## 30. DATABASE MIGRATIONS

- Managed via EF Core.
- Created via: `dotnet ef migrations add <Name> --project src/Tablo.Infrastructure --startup-project src/Tablo.Api`
- **Production Policy**: Applied via a controlled runner (`tablo-migration-runner`). Automatic migrations on app startup in production are explicitly discouraged.

## 31. TESTING

- Unit Tests: `Tablo.UnitTests`
- Integration Tests: `Tablo.IntegrationTests`
- Execution: `dotnet test`
- Verifies: Auth, tenant isolation, orders, inventory.

## 32. PERFORMANCE

- **AsNoTracking**: Used in EF Core for read-only queries.
- **S3 Presigned URL caching**: URLs cached to reduce AWS API calls.
- **Code splitting**: React.lazy used in frontend.

## 33. API DOCUMENTATION

- **Public Payments Intent**: `POST /api/v1/public/payments/intent`
- **Public Payments Verify**: `POST /api/v1/public/payments/verify`
- **Public Payments Webhook**: `POST /api/v1/public/payments/webhook/{gateway}`
- **Health Checks**: `GET /health/live`, `GET /api/v1/health`
*(View Swagger UI at `/swagger` locally for full schema).*

## 34. FRONTEND ROUTE MAP

- `/`: Public landing/QR target.
- `/menu`: Public menu.
- `/admin`: Platform admin dashboard.
- `/restaurant`: Restaurant owner/staff dashboard.
- `/scanner`: Bill processing scanner.

## 35. BUSINESS RULES THAT MUST NOT BREAK

## Critical Invariants
1. Restaurant tenant isolation must never be bypassed.
2. Platform Admin must remain isolated from restaurant tenant operations.
3. Razorpay is for customer food-order payment.
4. Customer payment must be verified by backend webhook/endpoint.
5. Paid orders must not be billed twice.
6. Duplicate billing must return HTTP 409 Conflict.
7. Inventory reservations expire after 5 minutes.
8. S3 bucket remains private.
9. Presigned URLs must be used for private images.
10. Secrets must never enter source control/frontend/logs.
11. Production migrations must be controlled.
12. Do not reintroduce removed subscription architecture (Stripe/SaaS).

## 36. DEPLOYMENT GUIDE

- **Backend**: Build Docker container `Dockerfile`. Push to AWS Lightsail Container Registry. Update Lightsail deployment version.
- **Frontend**: AWS Amplify auto-builds and deploys the `production` branch.
- **Database**: Apply migrations using a secure runner.

## 37. ROLLBACK PROCEDURE

- **Frontend**: Revert commit in GitHub; Amplify auto-deploys previous version.
- **Backend**: Deploy previous container tag in Lightsail.
- **Database**: Do NOT rollback destructively. Create a forward-fix migration if schema changes are problematic.

## 38. PRODUCTION VERIFICATION CHECKLIST

[ ] AWS account/region verified (ap-south-1)
[ ] Backend running (Lightsail)
[ ] Database available and private
[ ] Health live (`/health/live`)
[ ] Health ready (`/health/ready`)
[ ] Frontend loads (Amplify)
[ ] Authentication works
[ ] Public menu accessible
[ ] S3 Bucket Private, Presigned URLs work
[ ] CloudWatch logging active

**Unverified Evidence Gaps:**
- Direct production DB row-count verification was omitted due to secure private network posture.
- Some frontend UI assertions on inner pages were not programmatically automated.

## 39. TROUBLESHOOTING GUIDE

- **API returns 500 / Exception Logs empty**: Check CloudWatch `/tablo/production/api`.
- **S3 upload failure**: Ensure IAM role has `s3:PutObject` permissions.
- **Duplicate billing returning 500**: Verify Exact-Once billing returns 409, if it fails, check DB transactions.
- **CORS failure**: Ensure Amplify domain is in `AllowedOrigins`.

## 40. KNOWN ISSUES / EVIDENCE GAPS

- Direct production DB row-count verification may not have been performed in the latest smoke test.
- Some individual frontend UI assertions may not have been programmatically re-run during the latest final live verification.
- Historical Git secret exposure exists.
- Credential rotations are deferred.

## 41. SECURITY DEFERRED ITEMS

## Deferred Security Actions
1. **AWS credential rotation**: Current keys are active, need rotation.
2. **JWT secret rotation**: Needed for production safety.
3. **Production DB password rotation**: Needed.
4. **Historical Git secret scrubbing**: BFG/filter-repo must be run.
*(These do not block active development but must be completed before public launch).*

## 42. PROJECT HISTORY

- Setup Clean Architecture.
- Developed Multi-tenant Auth.
- Implemented Order flow.
- Integrated S3 and SignalR (Inventory).
- Added Exactly-Once Billing & Inventory logic.
- Production Deployment to AWS Lightsail & Amplify.
- Final Live Verification completed.

## 43. FUTURE DEVELOPER GUIDELINES

## Rules for Future Development
- Inspect before modifying.
- Preserve Clean Architecture.
- Preserve tenant isolation.
- Preserve exactly-once billing.
- Do not commit secrets.
- Do not modify production AWS without approval.
- Run tests before committing.

## 44. "WHERE TO LOOK" QUICK REFERENCE

| Concern | Primary location |
|---------|-----------------|
| Authentication | `Tablo.Infrastructure/Identity` |
| Orders | `Tablo.Application/Orders` |
| Payments | `Tablo.Application/Payments` |
| S3 | `Tablo.Infrastructure/Services/Storage` |
| Database/Migrations | `Tablo.Infrastructure/Persistence` |
| Tests | `tests/Tablo.UnitTests`, `tests/Tablo.IntegrationTests` |
| Frontend API client | `frontend/tablo-web/src/api` |

## 45. NEW DEVELOPER FIRST-DAY CHECKLIST

[ ] Clone repository
[ ] Read this handover
[ ] Understand architecture
[ ] Configure local environment
[ ] Start backend
[ ] Start frontend
[ ] Verify health
[ ] Login
[ ] Explore Platform Admin & Restaurant flows
[ ] Run unit tests

## 46. FINAL PROJECT STATUS

## Current Project Status
- **Development status**: Features complete according to scope.
- **Production status**: Live in AWS ap-south-1.
- **Frontend status**: Deployed via Amplify (`production` branch).
- **Backend status**: Deployed via Lightsail Containers.
- **Database status**: Private PostgreSQL running securely.
- **Security status**: Robust runtime security, but deferred key rotations remain.
- **Known evidence gaps**: Direct DB row counting and inner-page programmatic UI tests omitted in final live check.
