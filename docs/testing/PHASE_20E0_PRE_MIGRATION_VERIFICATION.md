# TABLO Phase 20E-0 — Pre-Migration Verification

## 1. AWS CLI Verification
- **Status:** PASS
- **AWS Account ID:** 906950728569
- **Active Region:** ap-south-1
- **STS Caller Identity:** Validated. ExpiredTokenException is resolved.
- **Lightsail Container Service:** `tablo-api` exists (Active Deployment: 10)
- **Lightsail Database:** `tablo-prod-db` exists
- **Lightsail Instance:** `tablo-migration-runner` exists
- **CloudWatch Log Group:** `/tablo/production/api` exists. Retention is 30 days.

## 2. Production Database Counts
Using the SSH Tunnel for a secure read-only count query, the results are:
- `restaurants`: 1
- `employees`: 2
- `orders`: 3
- `payments`: 4
- `restaurant_tables`: 0
- `menu_items`: 3
- `menu_categories`: 3
- `AuditLogs`: 1

`restaurant_tables` is verified to have exactly 0 rows.

## 3. restaurant_tables Usage Audit
`restaurant_tables` is heavily embedded into the core system, with 285+ references across the codebase.

## 4. Backend References
- **Domain:** `RestaurantTable.cs` is a primary entity. `Order.cs` has a nullable `RestaurantTableId`.
- **EF Core:** `ApplicationDbContext` includes `DbSet<RestaurantTable>`. `OrderConfiguration` defines the foreign key relationship.
- **DTOs:** `RestaurantTableResponse`, `CreateTableRequest`, etc.
- **PDF Generation:** `PdfReceiptService.cs` actively prints the table number on the receipt (`Table: {order.Table.TableNumber}`).
- **Integration Tests:** Dozens of tests in `CustomerFlowUnitTests`, `TableAndQrIntegrationTests`, and `OrderIntegrationTests` rely on it.
- **Active/Dead:** ACTIVE

## 5. Frontend References
- **Frontend State & Components:** `MenuPage.tsx` displays the table number (`Table {menu.tableNumber}`). `CheckoutPage.tsx` and `PaymentSuccessPage.tsx` display it as well.
- **API Clients:** Interfaces heavily reference `tableNumber` and `restaurantTableId` in `/src/services/api.ts` and `collectionApi.ts`.
- **Active/Dead:** ACTIVE

## 6. Migration History References
- **Created By:** `20260819112042_AddRestaurantTables.cs`
- **Modified By:** `20260819114424_AddOrderEngine.cs` (Added FK from Orders) and `20260823083027_AddOrderIdempotency` (snapshot metadata updates).
- **Dependencies:** Removing it would absolutely require a migration, as it would mean dropping the DbSet, dropping foreign keys from `orders`, and removing the table.

## 7. Database Dependency References (PostgreSQL Metadata)
- **FK_restaurant_tables_restaurants_RestaurantId**: `restaurant_tables` -> `restaurants`
- **FK_orders_restaurant_tables_RestaurantTableId**: `orders` -> `restaurant_tables`
- Dropping this table requires first dropping the constraint on `orders`.

## 8. Architectural Classification
**A. ACTIVELY USED — MUST KEEP**
While the production table currently has 0 rows, the feature is fundamentally integrated into both frontend customer flows and backend receipt generation, order structuring, and database foreign keys. Removing it is not trivial and would gut a core feature.

## 9. Phase 20E Blocker Status
- **AWS Session:** Resolved. The CLI works without errors.
- **EF Migration History:** Verified that `20260924133332_AddAuditLogCorrelationId` currently has **0 rows** in `__EFMigrationsHistory`. (Blocker exists but is ready for resolution via Phase 20E-1 script).

## 10. Recommendation
**READY FOR PHASE 20E-1**
