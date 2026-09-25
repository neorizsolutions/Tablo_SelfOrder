# TABLO Phase 20E-1 — EF Core Migration History Reconciliation

## 1. Phase 20E-0 Prerequisites
- All read-only prerequisites were verified in Phase 20E-0.
- `AuditLogs.CorrelationId` is present in the database.
- Target migration `20260924133332_AddAuditLogCorrelationId` is absent from `__EFMigrationsHistory`.

## 2. Repository Migration Evidence
- **Exact MigrationId:** `20260924133332_AddAuditLogCorrelationId`
- **Class Name:** `AddAuditLogCorrelationId`
- **Namespace:** `Tablo.Infrastructure.Migrations`
- **ProductVersion:** `8.0.8` (Verified in `20260924133332_AddAuditLogCorrelationId.Designer.cs`).

## 3. Migration Up() Analysis
The `Up()` operation performs two actions:
1. `DropIndex(name: "IX_StockReservations_MenuItemId", table: "StockReservations");`
2. `AddColumn<string>(name: "CorrelationId", table: "AuditLogs", type: "character varying(100)", maxLength: 100, nullable: true);`

## 4. Migration Down() Analysis
The `Down()` operation reverts them:
1. `DropColumn(name: "CorrelationId", table: "AuditLogs");`
2. `CreateIndex(name: "IX_StockReservations_MenuItemId", table: "StockReservations", column: "MenuItemId");`

## 5. Production Schema Evidence
- `CorrelationId` in `AuditLogs` exists exactly once.
- Type: `character varying`
- Maximum length: 100
- Nullable: `YES`
- Note: The index `IX_StockReservations_MenuItemId` on `StockReservations` **still exists** in the production database.

## 6. Existing __EFMigrationsHistory Evidence
The table exists and contains earlier migrations. The most recent migrations are:
- `20260919074110_AddAuditLogs` (`ProductVersion`: `8.0.8`)
- `20260919070015_RemoveSubscriptionManagement` (`ProductVersion`: `8.0.8`)

`20260924133332_AddAuditLogCorrelationId` is missing (0 occurrences).

## 7. Exact MigrationId
`20260924133332_AddAuditLogCorrelationId`

## 8. Exact ProductVersion
`8.0.8`

## 9. Exact Proposed Idempotent SQL
```sql
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
SELECT '20260924133332_AddAuditLogCorrelationId', '8.0.8'
WHERE NOT EXISTS (
    SELECT 1 FROM "__EFMigrationsHistory" 
    WHERE "MigrationId" = '20260924133332_AddAuditLogCorrelationId'
);
```

## 10. Schema-vs-Migration Comparison
1. The migration would attempt to create `CorrelationId` in `AuditLogs` and drop `IX_StockReservations_MenuItemId`.
2. In production, `CorrelationId` already exists, but `IX_StockReservations_MenuItemId` has not been dropped.
3. Executing the migration now would be **unsafe** because `AddColumn` will crash with a `42701 duplicate_column` error since `CorrelationId` is already present.
4. Recording the migration in `__EFMigrationsHistory` is sufficient to reconcile the state and unblock deployment. The only schema drift will be an orphaned index (`IX_StockReservations_MenuItemId`), which is harmless for runtime operations.

## 11. Safety Analysis
- **Why the schema is already compatible:** The critical structural change (`CorrelationId`) matches the EF Core model expectations.
- **Why the migration must not be rerun:** Attempting to add an existing column will cause EF Core to crash during deployment startup.
- **Why recording history reconciles EF:** It tells EF Core that the state expected by `20260924133332_AddAuditLogCorrelationId` is reached, preventing it from executing the unsafe `Up()` method.
- **What happens if we deploy without reconciling:** The startup migration runner (or automatic `dbContext.Database.MigrateAsync()`) will attempt to apply the missing migration, crashing the container and bringing down the API.
- **Why the proposed INSERT is safe:** It is strictly idempotent using `WHERE NOT EXISTS`. It touches no data, mutates no structure, and only inserts a metadata row.

## 12. Rollback Procedure
If the insert needs to be reverted, we execute:
```sql
DELETE FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20260924133332_AddAuditLogCorrelationId';
```
This safely removes the metadata row without dropping the `CorrelationId` column.

## 13. Post-Execution Verification Queries
```sql
-- 1. Verify exact occurrence and ProductVersion
SELECT "MigrationId", "ProductVersion" 
FROM "__EFMigrationsHistory" 
WHERE "MigrationId" = '20260924133332_AddAuditLogCorrelationId';

-- 2. Verify AuditLogs.CorrelationId still exists correctly
SELECT column_name, data_type, character_maximum_length, is_nullable 
FROM information_schema.columns 
WHERE table_name = 'AuditLogs' AND column_name = 'CorrelationId';
```

## 14. Explicit Statement
**NO production modification was performed in this phase.**

READY FOR MIGRATION-HISTORY RECONCILIATION
