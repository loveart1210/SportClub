using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportClub.UI.Data.Migrations
{
    /// <inheritdoc />
    public partial class BackupCurrentState_20260323 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DaysPerSession",
                table: "Packages");

            migrationBuilder.RenameColumn(
                name: "DaysPerWeek",
                table: "Packages",
                newName: "TrainingDays");

            migrationBuilder.AddColumn<decimal>(
                name: "PackagePrice",
                table: "Packages",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 23, 16, 0, 27, 670, DateTimeKind.Utc).AddTicks(5860));

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 23, 16, 0, 27, 670, DateTimeKind.Utc).AddTicks(5863));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PackagePrice",
                table: "Packages");

            migrationBuilder.RenameColumn(
                name: "TrainingDays",
                table: "Packages",
                newName: "DaysPerWeek");

            migrationBuilder.AddColumn<int>(
                name: "DaysPerSession",
                table: "Packages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 23, 9, 20, 15, 882, DateTimeKind.Utc).AddTicks(7839));

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 23, 9, 20, 15, 882, DateTimeKind.Utc).AddTicks(7842));
        }
    }
}
