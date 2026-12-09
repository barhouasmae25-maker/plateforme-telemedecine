using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Telemedecine.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicineIdToPrescriptionItems : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MedicineId",
                table: "PrescriptionItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_PrescriptionItems_MedicineId",
                table: "PrescriptionItems",
                column: "MedicineId");

            migrationBuilder.AddForeignKey(
                name: "FK_PrescriptionItems_Medicines_MedicineId",
                table: "PrescriptionItems",
                column: "MedicineId",
                principalTable: "Medicines",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PrescriptionItems_Medicines_MedicineId",
                table: "PrescriptionItems");

            migrationBuilder.DropIndex(
                name: "IX_PrescriptionItems_MedicineId",
                table: "PrescriptionItems");

            migrationBuilder.DropColumn(
                name: "MedicineId",
                table: "PrescriptionItems");
        }
    }
}
