using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BlogApi.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAdminPasswordHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 8, 22, 1, 55, 8, 85, DateTimeKind.Utc).AddTicks(158));

            migrationBuilder.UpdateData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 8, 22, 1, 55, 8, 85, DateTimeKind.Utc).AddTicks(337));

            migrationBuilder.UpdateData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2025, 8, 22, 1, 55, 8, 85, DateTimeKind.Utc).AddTicks(339));

            migrationBuilder.UpdateData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 4,
                column: "CreatedAt",
                value: new DateTime(2025, 8, 22, 1, 55, 8, 85, DateTimeKind.Utc).AddTicks(340));

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedAt", "PasswordHash", "UpdatedAt" },
                values: new object[] { new DateTime(2025, 8, 22, 1, 55, 8, 84, DateTimeKind.Utc).AddTicks(1372), "$2a$11$biPyY20y.18Wj6Bj5SSM4.ueUTqwyXp/77uN8zxstcvs5HSuS0g66", new DateTime(2025, 8, 22, 1, 55, 8, 84, DateTimeKind.Utc).AddTicks(1577) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 1,
                column: "CreatedAt",
                value: new DateTime(2025, 8, 22, 1, 42, 51, 360, DateTimeKind.Utc).AddTicks(5921));

            migrationBuilder.UpdateData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 2,
                column: "CreatedAt",
                value: new DateTime(2025, 8, 22, 1, 42, 51, 360, DateTimeKind.Utc).AddTicks(6144));

            migrationBuilder.UpdateData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 3,
                column: "CreatedAt",
                value: new DateTime(2025, 8, 22, 1, 42, 51, 360, DateTimeKind.Utc).AddTicks(6146));

            migrationBuilder.UpdateData(
                table: "Tags",
                keyColumn: "Id",
                keyValue: 4,
                column: "CreatedAt",
                value: new DateTime(2025, 8, 22, 1, 42, 51, 360, DateTimeKind.Utc).AddTicks(6148));

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreatedAt", "PasswordHash", "UpdatedAt" },
                values: new object[] { new DateTime(2025, 8, 22, 1, 42, 51, 359, DateTimeKind.Utc).AddTicks(8081), "$2a$11$8eQWrHqvQwgK6fG9.vDhUeqvXpxvC8v7J2FoO1OmFoO1OmFoO1", new DateTime(2025, 8, 22, 1, 42, 51, 359, DateTimeKind.Utc).AddTicks(8252) });
        }
    }
}
