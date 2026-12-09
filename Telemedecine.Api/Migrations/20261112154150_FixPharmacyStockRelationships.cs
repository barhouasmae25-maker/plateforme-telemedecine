using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Telemedecine.Api.Migrations
{
    /// <inheritdoc />
    public partial class FixPharmacyStockRelationships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pharmacists_AspNetUsers_UserId",
                table: "Pharmacists");

            migrationBuilder.DropForeignKey(
                name: "FK_PharmacyStocks_Medicines_MedicineId",
                table: "PharmacyStocks");

            migrationBuilder.DropForeignKey(
                name: "FK_PharmacyStocks_Pharmacists_PharmacistId",
                table: "PharmacyStocks");

            migrationBuilder.DropIndex(
                name: "IX_PharmacyStocks_PharmacistId",
                table: "PharmacyStocks");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                table: "PharmacyStocks",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyStocks_PharmacistId_MedicineId",
                table: "PharmacyStocks",
                columns: new[] { "PharmacistId", "MedicineId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Pharmacists_AspNetUsers_UserId",
                table: "Pharmacists",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PharmacyStocks_Medicines_MedicineId",
                table: "PharmacyStocks",
                column: "MedicineId",
                principalTable: "Medicines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PharmacyStocks_Pharmacists_PharmacistId",
                table: "PharmacyStocks",
                column: "PharmacistId",
                principalTable: "Pharmacists",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Pharmacists_AspNetUsers_UserId",
                table: "Pharmacists");

            migrationBuilder.DropForeignKey(
                name: "FK_PharmacyStocks_Medicines_MedicineId",
                table: "PharmacyStocks");

            migrationBuilder.DropForeignKey(
                name: "FK_PharmacyStocks_Pharmacists_PharmacistId",
                table: "PharmacyStocks");

            migrationBuilder.DropIndex(
                name: "IX_PharmacyStocks_PharmacistId_MedicineId",
                table: "PharmacyStocks");

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                table: "PharmacyStocks",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(10,2)",
                oldPrecision: 10,
                oldScale: 2);

            migrationBuilder.CreateIndex(
                name: "IX_PharmacyStocks_PharmacistId",
                table: "PharmacyStocks",
                column: "PharmacistId");

            migrationBuilder.AddForeignKey(
                name: "FK_Pharmacists_AspNetUsers_UserId",
                table: "Pharmacists",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PharmacyStocks_Medicines_MedicineId",
                table: "PharmacyStocks",
                column: "MedicineId",
                principalTable: "Medicines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PharmacyStocks_Pharmacists_PharmacistId",
                table: "PharmacyStocks",
                column: "PharmacistId",
                principalTable: "Pharmacists",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
