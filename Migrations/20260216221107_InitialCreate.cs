using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace CardOptimizer.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Banks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Banks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CreditCards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BankId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreditCards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CreditCards_Banks_BankId",
                        column: x => x.BankId,
                        principalTable: "Banks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RewardCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CreditCardId = table.Column<int>(type: "int", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Multiplier = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsRotating = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveStartDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EffectiveEndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SourceUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RewardCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RewardCategories_CreditCards_CreditCardId",
                        column: x => x.CreditCardId,
                        principalTable: "CreditCards",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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

            migrationBuilder.CreateIndex(
                name: "IX_CreditCards_BankId",
                table: "CreditCards",
                column: "BankId");

            migrationBuilder.CreateIndex(
                name: "IX_RewardCategories_CreditCardId",
                table: "RewardCategories",
                column: "CreditCardId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RewardCategories");

            migrationBuilder.DropTable(
                name: "CreditCards");

            migrationBuilder.DropTable(
                name: "Banks");
        }
    }
}
