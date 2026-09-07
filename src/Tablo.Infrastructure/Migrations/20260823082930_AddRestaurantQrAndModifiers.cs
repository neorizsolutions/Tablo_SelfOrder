using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRestaurantQrAndModifiers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "QrToken",
                table: "restaurants",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SelectedModifiersJson",
                table: "order_items",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "menu_item_modifiers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    MenuItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    RestaurantId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastModifiedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_menu_item_modifiers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_menu_item_modifiers_menu_items_MenuItemId",
                        column: x => x.MenuItemId,
                        principalTable: "menu_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("UPDATE restaurants SET \"QrToken\" = md5(random()::text) WHERE \"QrToken\" = '';");

            migrationBuilder.CreateIndex(
                name: "IX_restaurants_QrToken",
                table: "restaurants",
                column: "QrToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_menu_item_modifiers_MenuItemId",
                table: "menu_item_modifiers",
                column: "MenuItemId");

            migrationBuilder.CreateIndex(
                name: "IX_menu_item_modifiers_RestaurantId",
                table: "menu_item_modifiers",
                column: "RestaurantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "menu_item_modifiers");

            migrationBuilder.DropIndex(
                name: "IX_restaurants_QrToken",
                table: "restaurants");

            migrationBuilder.DropColumn(
                name: "QrToken",
                table: "restaurants");

            migrationBuilder.DropColumn(
                name: "SelectedModifiersJson",
                table: "order_items");
        }
    }
}
