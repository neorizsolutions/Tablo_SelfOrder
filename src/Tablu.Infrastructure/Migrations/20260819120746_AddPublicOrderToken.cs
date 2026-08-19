using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablu.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPublicOrderToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PublicOrderToken",
                table: "orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("UPDATE orders SET \"PublicOrderToken\" = md5(random()::text);");

            migrationBuilder.CreateIndex(
                name: "IX_orders_PublicOrderToken",
                table: "orders",
                column: "PublicOrderToken",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_orders_PublicOrderToken",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "PublicOrderToken",
                table: "orders");
        }
    }
}
