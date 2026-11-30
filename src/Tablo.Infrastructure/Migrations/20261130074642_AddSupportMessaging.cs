using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSupportMessaging : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "support_messages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RestaurantId = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderId = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    FromSupport = table.Column<bool>(type: "boolean", nullable: false),
                    Body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ClientMessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastModifiedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_support_messages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_support_messages_employees_SenderId",
                        column: x => x.SenderId,
                        principalTable: "employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_support_messages_restaurants_RestaurantId",
                        column: x => x.RestaurantId,
                        principalTable: "restaurants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "Id", "CreatedUtc", "LastModifiedUtc", "Name", "RestaurantId" },
                values: new object[] { new Guid("7f0941ba-9058-4837-bf21-a5de5b3d6210"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), null, "SupportAgent", null });

            migrationBuilder.InsertData(
                table: "employees",
                columns: new[] { "Id", "CreatedUtc", "Email", "IsActive", "LastModifiedUtc", "PasswordHash", "RestaurantId", "RoleId", "Username" },
                values: new object[] { new Guid("07d320bc-620b-4fd3-aa48-1dedb64913e5"), new DateTime(2026, 11, 30, 0, 0, 0, 0, DateTimeKind.Utc), "support@tablo.com", true, null, "350000.80512D2D3860104BB3B32CACAF7BD3AD.F512484B21440711DB34F090B437E8A5D6D8551307FBEBA995325AC120908ABA", null, new Guid("7f0941ba-9058-4837-bf21-a5de5b3d6210"), "Tablo Support" });

            migrationBuilder.CreateIndex(
                name: "IX_support_messages_RestaurantId_CreatedUtc_Id",
                table: "support_messages",
                columns: new[] { "RestaurantId", "CreatedUtc", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_support_messages_SenderId_ClientMessageId",
                table: "support_messages",
                columns: new[] { "SenderId", "ClientMessageId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "support_messages");

            migrationBuilder.DeleteData(
                table: "employees",
                keyColumn: "Id",
                keyValue: new Guid("07d320bc-620b-4fd3-aa48-1dedb64913e5"));

            migrationBuilder.DeleteData(
                table: "roles",
                keyColumn: "Id",
                keyValue: new Guid("7f0941ba-9058-4837-bf21-a5de5b3d6210"));
        }
    }
}
