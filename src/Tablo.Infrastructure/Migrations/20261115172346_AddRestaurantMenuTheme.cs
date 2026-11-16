using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRestaurantMenuTheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "CustomMenuThemeEnabled",
                table: "restaurants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MenuAccentColor",
                table: "restaurants",
                type: "text",
                nullable: false,
                defaultValue: "#006b2e");

            migrationBuilder.AddColumn<string>(
                name: "MenuPrimaryColor",
                table: "restaurants",
                type: "text",
                nullable: false,
                defaultValue: "#008a3b");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomMenuThemeEnabled",
                table: "restaurants");

            migrationBuilder.DropColumn(
                name: "MenuAccentColor",
                table: "restaurants");

            migrationBuilder.DropColumn(
                name: "MenuPrimaryColor",
                table: "restaurants");
        }
    }
}
