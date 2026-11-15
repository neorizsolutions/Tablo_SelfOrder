using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Tablo.Infrastructure.Persistence;

namespace Tablo.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261115170000_RestoreOwnerCounterBillingPermission")]
public sealed class RestoreOwnerCounterBillingPermission : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO permissions ("Id", "Name", "CreatedUtc")
            VALUES ('74c2b611-e679-4719-b998-61a9953e5202', 'order.create', CURRENT_TIMESTAMP)
            ON CONFLICT ("Name") DO NOTHING;

            INSERT INTO role_permissions ("RoleId", "PermissionId")
            SELECT r."Id", p."Id"
            FROM roles r
            CROSS JOIN permissions p
            WHERE r."Name" = 'RestaurantOwner'
              AND r."RestaurantId" IS NULL
              AND p."Name" = 'order.create'
            ON CONFLICT ("RoleId", "PermissionId") DO NOTHING;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Retain permission data because existing owners may already depend on it.
    }
}
