# Tablo

Tablo is a multi-tenant restaurant platform. Guests can browse a QR menu or order and pay from their phones. Restaurant teams manage a shared catalog, collect online orders, take cash at the counter, and view reports. Platform admins manage restaurants and restaurant-level feature access.

## Start here for every task

Read this README first. Use the map below to open the entry points, tests, and documentation relevant to the request. Follow dependencies as needed. A full repository scan is only useful when a task genuinely spans the system or the relevant entry point cannot be located. Check Git status before editing and preserve unrelated work. Update this README when a change makes its workflow, paths, or behavior inaccurate.

## Stack and repository map

| Area | Location |
| --- | --- |
| Backend solution | [Tablo.sln](Tablo.sln). ASP.NET Core .NET 8, EF Core, PostgreSQL |
| HTTP routes and authorization | [Tablo.Api](src/Tablo.Api), especially Controllers/v1 |
| Use cases, DTOs, and service interfaces | [Tablo.Application](src/Tablo.Application) |
| Entities and enums | [Tablo.Domain](src/Tablo.Domain) |
| Persistence, migrations, entitlements, and integrations | [Tablo.Infrastructure](src/Tablo.Infrastructure) |
| React, TypeScript, Vite, and Tailwind | [tablo-web](frontend/tablo-web), with feature code under src/features |
| Automated checks | [Unit tests](tests/Tablo.UnitTests), [integration tests](tests/Tablo.IntegrationTests) |
| Deeper context | [Architecture](docs/architecture/TABLO_ARCHITECTURE.md), [functional flows](docs/architecture/TABLO_FUNCTIONAL_FLOWS.md), [handover](docs/TABLO_PROJECT_HANDOVER.md) |

The repository is the Tablu folder inside the workspace. Git commands and backend commands below run from that folder. Integrations include Razorpay for online payments, S3 for media, SignalR for inventory updates, and CloudWatch for logging.

## Product flows and entry points

- **Overview and sign-in.** The public overview is at /, and sign-in is at /login. Start with [AppRouter](frontend/tablo-web/src/app/router/AppRouter.tsx) and [AuthProvider](frontend/tablo-web/src/app/providers/AuthProvider.tsx) for redirects, route protection, and session refresh. Restaurant and platform users have separate dashboards.
- **Catalog and QR Digital Menu.** Staff maintain a shared catalog under /menu. Guests browse at /digital-menu/:qrToken. Catalog management is available to authorized staff on menu-only plans.
- **QR Ordering.** Guests open /menu/:qrToken, choose items and modifiers, and proceed through checkout and Razorpay payment. The backend controls pricing, stock reservations, and payment verification. The success route uses a public order token. Eligible orders can be handed over with Collection Scanner at /scanner.
- **Counter Billing.** Staff open /counter-billing, select items and modifiers, then Save & Print Bill to persist an unpaid bill before collecting payment. Open Unpaid Bills recovers outstanding bills across sessions. Collect Payment supports Cash, Card, UPI, or Mixed (any combination); the allocated amounts must exactly equal the saved total. Cash received must cover its allocation, with change only against cash. Staff confirm external card/UPI collection before Mark as Paid; this records those methods and does not charge a terminal or initiate a UPI transfer. Payment retries with identical details return the existing paid bill; different details are rejected. Stock is deducted once when the bill is created and restored if an unpaid counter order is cancelled. Unpaid printouts are clearly labelled; after settlement, the receipt shows each payment allocation. No schema migration is required. The legacy submit API still supports immediate cash sales for existing callers. Each print job includes the customer receipt followed by a price-free kitchen order slip (KOT) on the same continuous 80mm paper with a dashed tear line. Both share the bill number; past bill lookup and order-history kitchen copies are marked as duplicates. Select continuous roll paper in the printer driver; no page break or cut is requested between copies. New sales require both the Counter Billing module and the existing order.create permission. Historical receipt reprints use order.view and remain accessible from order history and past bill lookup even when new counter sales are disabled. Start with [CounterBillingController](src/Tablo.Api/Controllers/v1/CounterBillingController.cs) and [CounterBillingService](src/Tablo.Application/CounterBilling/CounterBillingService.cs).
- **Inventory and stock management.** Authorized staff monitor and adjust stock at /stock. The screen provides live service metrics (Available to Sell, Physical On-Hand, Active Online Reservations, Low Stock alerts, and Sold Out items) with quick filters and real-time SignalR notifications. Physical on-hand stock (`StockQuantity`) in the kitchen/counter is distinguished from temporary online checkout holds (`StockReservations` with 5-minute expiry), where `Available = max(0, StockQuantity - ActiveReservations)`. QR checkouts create temporary reservations and deduct physical on-hand stock only upon successful payment verification or webhook delivery; expired reservations are automatically cleared without altering physical on-hand stock. Counter Billing cash sales validate available units and deduct physical on-hand stock atomically within a database transaction after acquiring row-level locks and refreshing entity state, guaranteeing serialized protection against concurrent overselling. Staff with `menu.update` can record stock adjustments (Restock, Physical Count, Waste/Spoilage, Damaged, Return) with reasons and notes, creating immutable audit logs (`AuditAction.InventoryAdjusted = 13`) queryable by staff with `menu.view` at GET /api/v1/menu/items/stock-adjustments.
- **Reporting.** Start with [ReportsService](src/Tablo.Application/Services/ReportsService.cs). Order counts, total revenue, and daily sales use order channel and order creation date (`CreatedUtc`). The cash and online revenue breakdown uses paid payment records filtered by payment date (`CreatedUtc`) and grouped by gateway (excluding payments for cancelled and refunded orders), falling back to order channel when the payment summary is empty. Total revenue can differ from cash and online totals not only due to legacy orders without payment records, but also when orders and payments cross reporting date boundaries or when multiple payment records exist for an order. Verify refund, duplicate-payment, and legacy-data behavior when changing these aggregates.
- **Orders.** The restaurant Orders page defaults to Today and offers This Week (Monday–Sunday), This Month, and inclusive Custom Dates. Dates use the device’s local timezone; the API receives UTC start and exclusive end instants and applies them before counting and pagination. Existing single-date API requests retain UTC-day behavior. The chosen range is preserved in the page URL.
- **Platform administration.** Use /platform/restaurants/:id to set feature access for each restaurant. The restaurant directory remains at /platform/restaurants.

## Menu workspace and restaurant access

Menu-only staff see a menu workspace with QR controls and catalog counts for total, available, unavailable, and inactive items when they have menu.view. Staff with menu.update can switch item availability in the shared catalog. Digital Menu displays unavailable items as such, and online ordering excludes them. Super Admin uses one restaurant-wide block or restore control. Delete removes the restaurant from the directory and revokes access while retaining historical data.

## Restaurant feature access

Super Admin can switch Orders / Self-service Ordering, Collection Scanner, Counter Billing, Digital Menu, and Reports individually. Collection Scanner requires Self-service Ordering and switches off when ordering is disabled. Employee permissions and restaurant status still apply. Legacy plan records remain for existing assignments. Historical receipts remain available through Dashboard → Receipt Lookup with order.view. Already initiated online payments can still reconcile after ordering is disabled.

Reports and the order export use inclusive UTC dates. The export lists orders by creation date. Payment collection figures use payment record dates, subject to the legacy fallback described above.

## Run and verify locally

Use .NET 8 SDK, Node.js with npm, and an isolated PostgreSQL database. See [development setup](docs/setup/development-setup.md) and [database setup](docs/setup/database-setup.md) for configuration. The API reads the DefaultConnection connection string. Use local test credentials and avoid applying migrations to a shared or production database during verification.

From the repository root, run dotnet restore, dotnet test Tablo.sln, and dotnet run --project src/Tablo.Api --launch-profile http as needed. The local API base is http://localhost:5130/api/v1.

From frontend/tablo-web, run npm ci, then npm run dev. The default frontend URL is http://localhost:5173. Run npm run build and npm run lint for frontend changes.

For a browser pilot, check desktop and mobile overview, sign-in and redirects, QR deep links, feature assignment, module changes in an existing staff session, and counter cash with change and receipt reprint. Use a test payment environment for Razorpay. Verify physical printing with the pilot printer.

## Frontend deployment on Vercel

Import the Git repository into Vercel. Set the Root Directory to `frontend/tablo-web`, the Production Branch to `production`, and the Node.js version to 24.x. The checked-in Vercel config runs the lockfile install and Vite build, serves `dist`, and supports direct SPA links such as `/login` and QR menu routes.

Set these variables in the Vercel Production environment and rebuild after changing them:

| Variable | Production value |
| --- | --- |
| `VITE_API_BASE_URL` | `https://tablo-api.x9dm3bczf8578.ap-south-1.cs.amazonlightsail.com/api/v1` |
| `VITE_SIGNALR_BASE_URL` | `https://tablo-api.x9dm3bczf8578.ap-south-1.cs.amazonlightsail.com` |

Add the exact Vercel site origin to the Lightsail API CORS allowlist alongside the existing production origins. After deployment, smoke-test the homepage, a direct link to login, sign-in, a QR menu, and inventory updates over SignalR.

## Super Admin operations

Tablo Billing lists paid and overdue restaurants and restaurants without a recorded payment. Each verified payment has a printable receipt with a stable bill number, payment reference, and next renewal date. The browser print dialog can save a copy as PDF.

The dashboard links to Needs Attention (/platform/attention) for restaurant access and setup checks, and Renewals (/platform/renewals) for annual subscription monitoring. Renewal status uses UTC calendar days and highlights dates due within 30 days and overdue dates. A recorded subscription end date takes precedence over the one-year registration anniversary. After confirming payment, a Super Admin can save the next renewal date, which is recorded in Audit Logs. Draft reminder opens an email draft for the owner. Manage access opens the restaurant profile for manual block or restore.

Set the recurring annual fee in INR when adding a restaurant or edit it from its Super Admin profile. Tablo Billing (/platform/billing) uses the configured fee for subsequent renewals and records verified bank transfers, UPI, card, and cash payments with their next renewal date in one transaction. Existing restaurants can have an unset fee until an admin configures it. The dashboard and Business Reports show configured annual fees and actual collections separately. Monthly collections use the recorded payment date in UTC. The Logs menu contains Audit Logs and Exception Logs. Support Cases and Follow-ups are hidden for future use. Apply the AddPlatformBusinessRecords and AddRestaurantAnnualFee database migrations before using these flows.

Support messaging is available to all active restaurant accounts at /support, independently of paid feature entitlements. Each restaurant has one private conversation with the support team. The dedicated SupportAgent login opens a support-only inbox at /support; Super Admin uses /platform/support and can initiate messages or reply in the same conversations. The team inbox includes restaurant search, recent-message previews, and pagination; message history is paginated and the latest view refreshes every 10 seconds. Messages are plain text (up to 4000 characters), retain sender attribution, and use a client message identifier to make network retries safe. The service checks active database accounts and restaurant ownership on every request, and SupportAgent API access is restricted to Support and its own authentication actions.

Apply the AddSupportMessaging migration before deploying the updated API. It creates support_messages and provisions the global SupportAgent role and support@tablo.com application login with the requested initial password stored only as a PBKDF2 hash. Existing account passwords are not reset on subsequent application starts. This is an in-app messaging login; no email mailbox is provisioned. Optional Resend alerts notify the configured support email about new restaurant messages, with a link to the private inbox rather than the message body. Support replies and historical messages do not trigger alerts. Entry points are SupportController, Application/Support/SupportService, and frontend/tablo-web/src/features/support/SupportPage.tsx.

Menu and profile edits normalize signed S3 display URLs to durable object keys. Legacy stored S3 URLs are resolved through storage for renewed links. Tester checklists are in docs/TABLO_TESTER_WORKBOOK.html and docs/TABLO_QA_HANDOVER.md.

RestoreOwnerCounterBillingPermission repairs legacy databases missing order.create and its standard RestaurantOwner role assignment. Counter Billing requires this permission as well as the restaurant module. Existing owner sessions must refresh their access token (or sign in again) after this permission repair.

Counter Billing resolves catalog image keys through the storage service before returning thumbnails. Customer menus default to Tablo green and white. Super Admin can enable custom menu themes per restaurant from its profile; authorized restaurant users can then choose one of 30 fixed two-color presets in Settings. The server validates the selected pair. Customer menu surfaces use solid colors and white backgrounds. Switching customization off immediately restores default colors on subsequent guest menu loads. Apply AddRestaurantMenuTheme before deploying this feature.

## Support email alerts (Resend)

Apply AddSupportEmailNotifications before enabling alerts. New restaurant messages are saved atomically with a delivery flag; the background worker checks every 30 seconds and keeps chat independent of email delivery. Completed sends are recorded, transient failures retry with exponential delays for up to six attempts, and permanent failures retain a controlled status for operator review. Stable Resend idempotency keys prevent duplicate sends within the provider's 24-hour window; automatic retries stop after 23 hours from message creation. Messages created while alerts are disabled are not queued. Application rollback can retain these additive columns and history.

Backend environment variables: SUPPORT_EMAIL_ENABLED=true, RESEND_API_KEY (secret), FROM_EMAIL=notifications@neorizsolutions.com, TO_EMAIL=neorizsolutions@gmail.com, and SUPPORT_INBOX_URL=https://tabloself.neorizsolutions.com/platform/support. The API key belongs only in ignored backend configuration or the deployment environment, never frontend VITE variables. Local email delivery defaults to disabled. The ignored containers.json is prepared with these values; its template contains placeholders only. Restart/redeploy the API after changing configuration. Provider acceptance is recorded as EmailNotificationSentUtc; it does not prove inbox delivery. Review Resend delivery events separately.
