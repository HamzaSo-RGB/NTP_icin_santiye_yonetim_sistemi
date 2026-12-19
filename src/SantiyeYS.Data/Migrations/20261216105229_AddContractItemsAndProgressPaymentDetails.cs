using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SantiyeYS.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContractItemsAndProgressPaymentDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Subcontractors",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "AdvanceDeduction",
                table: "ProgressPayments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "VatAmount",
                table: "ProgressPayments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "VatRate",
                table: "ProgressPayments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "WithholdingRate",
                table: "ProgressPayments",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ContractItemId",
                table: "ProgressPaymentItems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CumulativeQuantity",
                table: "ProgressPaymentItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "PozNo",
                table: "ProgressPaymentItems",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PreviousCumulativeQuantity",
                table: "ProgressPaymentItems",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateTable(
                name: "ContractItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContractId = table.Column<int>(type: "int", nullable: false),
                    PozNo = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContractItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContractItems_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProgressPaymentItems_ContractItemId",
                table: "ProgressPaymentItems",
                column: "ContractItemId");

            migrationBuilder.CreateIndex(
                name: "IX_ContractItems_ContractId",
                table: "ContractItems",
                column: "ContractId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProgressPaymentItems_ContractItems_ContractItemId",
                table: "ProgressPaymentItems",
                column: "ContractItemId",
                principalTable: "ContractItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProgressPaymentItems_ContractItems_ContractItemId",
                table: "ProgressPaymentItems");

            migrationBuilder.DropTable(
                name: "ContractItems");

            migrationBuilder.DropIndex(
                name: "IX_ProgressPaymentItems_ContractItemId",
                table: "ProgressPaymentItems");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Subcontractors");

            migrationBuilder.DropColumn(
                name: "AdvanceDeduction",
                table: "ProgressPayments");

            migrationBuilder.DropColumn(
                name: "VatAmount",
                table: "ProgressPayments");

            migrationBuilder.DropColumn(
                name: "VatRate",
                table: "ProgressPayments");

            migrationBuilder.DropColumn(
                name: "WithholdingRate",
                table: "ProgressPayments");

            migrationBuilder.DropColumn(
                name: "ContractItemId",
                table: "ProgressPaymentItems");

            migrationBuilder.DropColumn(
                name: "CumulativeQuantity",
                table: "ProgressPaymentItems");

            migrationBuilder.DropColumn(
                name: "PozNo",
                table: "ProgressPaymentItems");

            migrationBuilder.DropColumn(
                name: "PreviousCumulativeQuantity",
                table: "ProgressPaymentItems");
        }
    }
}
