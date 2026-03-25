using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SportClub.UI.Data.Migrations
{
    /// <inheritdoc />
    public partial class SeedInitialAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Accounts",
                columns: new[] { "AccountId", "Address", "CitizenId", "CreatedAt", "DateOfBirth", "Email", "FullName", "IsActive", "PasswordHash", "PhoneNumber", "Role", "Username" },
                values: new object[,]
                {
                    { 1, null, null, new DateTime(2026, 3, 16, 12, 56, 55, 886, DateTimeKind.Utc).AddTicks(1351), null, null, "Admin", true, "JAvlGPq9JyTdtvBO6x2llnRI1+gxwIyPqCKAn3THIKk=", null, 0, "admin" },
                    { 2, null, null, new DateTime(2026, 3, 16, 12, 56, 55, 886, DateTimeKind.Utc).AddTicks(1355), null, null, "Receptionist", true, "VUVSgELWG00y16cT2l0JF/E68tcc8v/l+OPGsRt4/9A=", null, 1, "reception" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Accounts",
                keyColumn: "AccountId",
                keyValue: 2);
        }
    }
}
