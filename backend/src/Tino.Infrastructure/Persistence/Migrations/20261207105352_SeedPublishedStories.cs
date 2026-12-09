using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Tino.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedPublishedStories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "catalogue",
                table: "Stories",
                columns: new[] { "Id", "CreatedAt", "IsPublished", "Slug", "Synopsis", "Title" },
                values: new object[,]
                {
                    { new Guid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1"), new DateTimeOffset(new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, "if-only-i-had-known", "A journey back home. A family finding its way to forgiveness. And a reminder that the stories we inherit can change the lives we build.", "The Last Ordinary Moment" },
                    { new Guid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2"), new DateTimeOffset(new DateTime(2026, 12, 7, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), true, "the-debt-deeper-than-an-ocean", "An illustrated story about Tawanda, a boy who learns that gratitude is a way of life: honouring parents, kindness, honesty and the quiet sacrifices that carry a family forward.", "The Debt Deeper Than an Ocean" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "catalogue",
                table: "Stories",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa1"));

            migrationBuilder.DeleteData(
                schema: "catalogue",
                table: "Stories",
                keyColumn: "Id",
                keyValue: new Guid("aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaa2"));
        }
    }
}

