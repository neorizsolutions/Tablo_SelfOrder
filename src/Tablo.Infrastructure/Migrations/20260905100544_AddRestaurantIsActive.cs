using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRestaurantIsActive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_orders_RestaurantId_CollectionToken",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "CollectedAtUtc",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "CollectionToken",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "IsCollected",
                table: "orders");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "restaurants",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "restaurants");

            migrationBuilder.AddColumn<DateTime>(
                name: "CollectedAtUtc",
                table: "orders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CollectionToken",
                table: "orders",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCollected",
                table: "orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_orders_RestaurantId_CollectionToken",
                table: "orders",
                columns: new[] { "RestaurantId", "CollectionToken" },
                unique: true,
                filter: "\"CollectionToken\" IS NOT NULL");
        }
    }
}
