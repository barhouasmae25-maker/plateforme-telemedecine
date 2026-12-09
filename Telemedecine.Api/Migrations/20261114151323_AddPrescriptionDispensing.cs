using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Telemedecine.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPrescriptionDispensing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DispensedAt",
                table: "Prescriptions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DispensedByPharmacistId",
                table: "Prescriptions",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Prescriptions_DispensedByPharmacistId",
                table: "Prescriptions",
                column: "DispensedByPharmacistId");

            migrationBuilder.AddForeignKey(
                name: "FK_Prescriptions_Pharmacists_DispensedByPharmacistId",
                table: "Prescriptions",
                column: "DispensedByPharmacistId",
                principalTable: "Pharmacists",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Prescriptions_Pharmacists_DispensedByPharmacistId",
                table: "Prescriptions");

            migrationBuilder.DropIndex(
                name: "IX_Prescriptions_DispensedByPharmacistId",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "DispensedAt",
                table: "Prescriptions");

            migrationBuilder.DropColumn(
                name: "DispensedByPharmacistId",
                table: "Prescriptions");
        }
    }
}
