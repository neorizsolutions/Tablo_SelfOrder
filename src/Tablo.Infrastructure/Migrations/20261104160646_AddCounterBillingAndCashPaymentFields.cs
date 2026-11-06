using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tablo.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCounterBillingAndCashPaymentFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AmountTendered",
                table: "payments",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CashierId",
                table: "payments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ChangeGiven",
                table: "payments",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "PaidAtUtc",
                table: "payments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CashierId",
                table: "orders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyPayloadHash",
                table: "orders",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_payments_CashierId",
                table: "payments",
                column: "CashierId");

            migrationBuilder.CreateIndex(
                name: "IX_orders_CashierId",
                table: "orders",
                column: "CashierId");

            migrationBuilder.AddForeignKey(
                name: "FK_orders_employees_CashierId",
                table: "orders",
                column: "CashierId",
                principalTable: "employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_payments_employees_CashierId",
                table: "payments",
                column: "CashierId",
                principalTable: "employees",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_orders_employees_CashierId",
                table: "orders");

            migrationBuilder.DropForeignKey(
                name: "FK_payments_employees_CashierId",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "IX_payments_CashierId",
                table: "payments");

            migrationBuilder.DropIndex(
                name: "IX_orders_CashierId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "AmountTendered",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "CashierId",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "ChangeGiven",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "PaidAtUtc",
                table: "payments");

            migrationBuilder.DropColumn(
                name: "CashierId",
                table: "orders");

            migrationBuilder.DropColumn(
                name: "IdempotencyPayloadHash",
                table: "orders");
        }
    }
}
