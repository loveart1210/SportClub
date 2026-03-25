using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportClub.UI.Data.Migrations
{
    /// <inheritdoc />
    public partial class PackagesBusinessAnalysis2_0 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "PricePerSession",
                table: "Packages",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SessionDurationHours",
                table: "Packages",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<int>(
                name: "SessionsPerWeek",
                table: "Packages",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql("UPDATE `Packages` SET `PricePerSession` = `Price`;");

            migrationBuilder.DropColumn(
                name: "Price",
                table: "Packages");

            migrationBuilder.DropColumn(
                name: "DurationDays",
                table: "Packages");

            migrationBuilder.DropColumn(
                name: "TrainingSchedule",
                table: "Packages");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "Packages",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "DurationDays",
                table: "Packages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TrainingSchedule",
                table: "Packages",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql("UPDATE `Packages` SET `Price` = `PricePerSession`;");

            migrationBuilder.DropColumn(
                name: "PricePerSession",
                table: "Packages");

            migrationBuilder.DropColumn(
                name: "SessionDurationHours",
                table: "Packages");

            migrationBuilder.DropColumn(
                name: "SessionsPerWeek",
                table: "Packages");
        }
    }
}
