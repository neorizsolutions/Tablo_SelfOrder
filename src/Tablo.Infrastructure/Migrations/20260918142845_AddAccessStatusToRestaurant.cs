using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAccessStatusToRestaurant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AccessStatus",
                table: "restaurants",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccessStatus",
                table: "restaurants");
        }
    }
}
