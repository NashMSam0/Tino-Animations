using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Tino.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StorySaleAvailability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsForSale",
                schema: "catalogue",
                table: "Stories",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.UpdateData(
                schema: "catalogue",
                table: "Stories",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1"),
                column: "IsForSale",
                value: true);

            migrationBuilder.UpdateData(
                schema: "catalogue",
                table: "Stories",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2"),
                column: "IsForSale",
                value: true);

            migrationBuilder.InsertData(
                schema: "catalogue",
                table: "Stories",
                columns: new[] { "Id", "CreatedAt", "IsForSale", "IsPublished", "Slug", "Synopsis", "Title" },
                values: new object[] { new Guid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa3"), new DateTimeOffset(new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), false, true, "in-search-of-gold-we-lost-diamonds", "A peaceful village leaves home in pursuit of gold, only to discover that wealth can cost time with family, friendships, peace and the simple blessings that made life happy.", "In Search of Gold, We Lost Diamonds" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "catalogue",
                table: "Stories",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa3"));

            migrationBuilder.DropColumn(
                name: "IsForSale",
                schema: "catalogue",
                table: "Stories");
        }
    }
}

