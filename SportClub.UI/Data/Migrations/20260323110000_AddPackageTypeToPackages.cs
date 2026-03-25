using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportClub.UI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPackageTypeToPackages : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PackageType",
                table: "Packages",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PackageType",
                table: "Packages");
        }
    }
}
