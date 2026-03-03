using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CardOptimizer.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 15);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 16);

            migrationBuilder.DeleteData(
                table: "RewardCategories",
                keyColumn: "Id",
                keyValue: 17);

            migrationBuilder.DeleteData(
                table: "CreditCards",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "CreditCards",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "CreditCards",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "CreditCards",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Banks",
                keyColumn: "Id",
                keyValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Banks",
                columns: new[] { "Id", "LogoUrl", "Name" },
                values: new object[] { 1, "https://www.chase.com/etc/designs/chase-ux/images/chase-logo.svg", "Chase" });

            migrationBuilder.InsertData(
                table: "CreditCards",
                columns: new[] { "Id", "BankId", "Description", "Name" },
                values: new object[,]
                {
                    { 1, 1, "5% cash back on rotating quarterly categories (up to $1,500), 5% on travel through Chase, 3% on dining and drugstores, 1% on everything else", "Chase Freedom Flex" },
                    { 2, 1, "1.5% cash back on all purchases, 3% on dining and drugstores, 5% on travel through Chase", "Chase Freedom Unlimited" },
                    { 3, 1, "3X points on dining, 3X on online grocery, 3X on select streaming, 2X on travel, 1X on everything else", "Chase Sapphire Preferred" },
                    { 4, 1, "3X points on travel, 10X on hotels and car rentals through Chase, 3X on dining, 1X on everything else", "Chase Sapphire Reserve" }
                });

            migrationBuilder.InsertData(
                table: "RewardCategories",
                columns: new[] { "Id", "Category", "CreditCardId", "EffectiveEndDate", "EffectiveStartDate", "IsRotating", "Multiplier", "SourceUrl" },
                values: new object[,]
                {
                    { 1, 1, 1, new DateTime(2026, 3, 31, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), true, 5.0m, "https://creditcards.chase.com/cash-back-credit-cards/freedom/flex" },
                    { 2, 2, 1, null, null, false, 3.0m, null },
                    { 3, 6, 1, null, null, false, 3.0m, null },
                    { 4, 3, 1, null, null, false, 5.0m, null },
                    { 5, 8, 1, null, null, false, 1.0m, null },
                    { 6, 2, 2, null, null, false, 3.0m, null },
                    { 7, 6, 2, null, null, false, 3.0m, null },
                    { 8, 3, 2, null, null, false, 5.0m, null },
                    { 9, 8, 2, null, null, false, 1.5m, null },
                    { 10, 2, 3, null, null, false, 3.0m, null },
                    { 11, 1, 3, null, null, false, 3.0m, null },
                    { 12, 7, 3, null, null, false, 3.0m, null },
                    { 13, 3, 3, null, null, false, 2.0m, null },
                    { 14, 8, 3, null, null, false, 1.0m, null },
                    { 15, 3, 4, null, null, false, 3.0m, null },
                    { 16, 2, 4, null, null, false, 3.0m, null },
                    { 17, 8, 4, null, null, false, 1.0m, null }
                });
        }
    }
}
