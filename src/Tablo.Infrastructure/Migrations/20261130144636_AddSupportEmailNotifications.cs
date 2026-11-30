using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSupportEmailNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmailNotificationAttempts",
                table: "support_messages",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailNotificationFirstAttemptUtc",
                table: "support_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailNotificationNextAttemptUtc",
                table: "support_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailNotificationPending",
                table: "support_messages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailNotificationSentUtc",
                table: "support_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailNotificationStatus",
                table: "support_messages",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailRestaurantName",
                table: "support_messages",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ReadAtUtc",
                table: "support_messages",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_support_messages_EmailNotificationPending_EmailNotification~",
                table: "support_messages",
                columns: new[] { "EmailNotificationPending", "EmailNotificationNextAttemptUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_support_messages_EmailNotificationPending_EmailNotification~",
                table: "support_messages");

            migrationBuilder.DropColumn(
                name: "EmailNotificationAttempts",
                table: "support_messages");

            migrationBuilder.DropColumn(
                name: "EmailNotificationFirstAttemptUtc",
                table: "support_messages");

            migrationBuilder.DropColumn(
                name: "EmailNotificationNextAttemptUtc",
                table: "support_messages");

            migrationBuilder.DropColumn(
                name: "EmailNotificationPending",
                table: "support_messages");

            migrationBuilder.DropColumn(
                name: "EmailNotificationSentUtc",
                table: "support_messages");

            migrationBuilder.DropColumn(
                name: "EmailNotificationStatus",
                table: "support_messages");

            migrationBuilder.DropColumn(
                name: "EmailRestaurantName",
                table: "support_messages");

            migrationBuilder.DropColumn(
                name: "ReadAtUtc",
                table: "support_messages");
        }
    }
}
