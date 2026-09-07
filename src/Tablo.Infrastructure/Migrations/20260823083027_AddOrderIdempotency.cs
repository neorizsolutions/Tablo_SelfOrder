using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdempotencyToken",
                table: "orders",
                type: "character varying(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_RestaurantId_IdempotencyToken",
                table: "orders",
                columns: new[] { "RestaurantId", "IdempotencyToken" },
                unique: true,
                filter: "\"IdempotencyToken\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_orders_RestaurantId_IdempotencyToken",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "IdempotencyToken",
                table: "orders");
        }
    }
}
