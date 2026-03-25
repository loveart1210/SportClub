using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportClub.UI.Data.Migrations
{
    /// <inheritdoc />
    public partial class BackupCurrentState_20260324 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Notes",
                table: "PaymentHistories");

            migrationBuilder.DropColumn(
                name: "PackageEndDate",
                table: "PaymentHistories");

            migrationBuilder.DropColumn(
                name: "PackageStartDate",
                table: "PaymentHistories");

            migrationBuilder.RenameColumn(
                name: "AmountPaid",
                table: "PaymentHistories",
                newName: "OrderAmount");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "PaymentHistories",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<decimal>(
                name: "FinalAmount",
                table: "PaymentHistories",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "PaymentCode",
                table: "PaymentHistories",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "PaymentMethod",
                table: "PaymentHistories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "PaymentHistories",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateTable(
                name: "MemberPackages",
                columns: table => new
                {
                    MemberPackageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    MemberId = table.Column<int>(type: "int", nullable: false),
                    PackageId = table.Column<int>(type: "int", nullable: false),
                    PaymentHistoryId = table.Column<int>(type: "int", nullable: false),
                    PackagePriceSnapshot = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    UsedSessions = table.Column<int>(type: "int", nullable: false),
                    TotalSessions = table.Column<int>(type: "int", nullable: false),
                    RemainingSessions = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MemberPackages", x => x.MemberPackageId);
                    table.ForeignKey(
                        name: "FK_MemberPackages_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "MemberId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MemberPackages_Packages_PackageId",
                        column: x => x.PackageId,
                        principalTable: "Packages",
                        principalColumn: "PackageId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MemberPackages_PaymentHistories_PaymentHistoryId",
                        column: x => x.PaymentHistoryId,
                        principalTable: "PaymentHistories",
                        principalColumn: "PaymentHistoryId",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 24, 18, 35, 42, 752, DateTimeKind.Local).AddTicks(2289));

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2026, 3, 24, 18, 35, 42, 752, DateTimeKind.Local).AddTicks(2298));

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackages_MemberId",
                table: "MemberPackages",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackages_PackageId",
                table: "MemberPackages",
                column: "PackageId");

            migrationBuilder.CreateIndex(
                name: "IX_MemberPackages_PaymentHistoryId",
                table: "MemberPackages",
                column: "PaymentHistoryId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MemberPackages");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "PaymentHistories");

            migrationBuilder.DropColumn(
                name: "FinalAmount",
                table: "PaymentHistories");

            migrationBuilder.DropColumn(
                name: "PaymentCode",
                table: "PaymentHistories");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "PaymentHistories");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "PaymentHistories");

            migrationBuilder.RenameColumn(
                name: "OrderAmount",
                table: "PaymentHistories",
                newName: "AmountPaid");

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "PaymentHistories",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<DateOnly>(
                name: "PackageEndDate",
                table: "PaymentHistories",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "PackageStartDate",
                table: "PaymentHistories",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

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
    }
}
