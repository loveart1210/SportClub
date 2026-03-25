using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportClub.UI.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemovePtBaseSalaryAndPenaltyRate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaseSalary",
                table: "PTs");

            migrationBuilder.DropColumn(
                name: "PenaltyRate",
                table: "PTs");

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 22, 6, 20, 11, 133, DateTimeKind.Utc).AddTicks(9354));

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 22, 6, 20, 11, 133, DateTimeKind.Utc).AddTicks(9357));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BaseSalary",
                table: "PTs",
                type: "decimal(65,30)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PenaltyRate",
                table: "PTs",
                type: "decimal(65,30)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 16, 12, 56, 55, 886, DateTimeKind.Utc).AddTicks(1351));

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 16, 12, 56, 55, 886, DateTimeKind.Utc).AddTicks(1355));
        }
    }
}
