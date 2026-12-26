using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace POSSystem.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReturnNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ReturnNotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Type = table.Column<int>(type: "int", nullable: false),
                    ReturnNo = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SourceId = table.Column<int>(type: "int", nullable: false),
                    SourceNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    SupplierId = table.Column<int>(type: "int", nullable: true),
                    PartyName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    WarehouseId = table.Column<int>(type: "int", nullable: false),
                    ReturnDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CreditAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RefundAmount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RefundMethod = table.Column<int>(type: "int", nullable: false),
                    Restocked = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnNotes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReturnNoteItems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReturnNoteId = table.Column<int>(type: "int", nullable: false),
                    SourceItemId = table.Column<int>(type: "int", nullable: false),
                    ProductId = table.Column<int>(type: "int", nullable: false),
                    VariantId = table.Column<int>(type: "int", nullable: true),
                    UnitId = table.Column<int>(type: "int", nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    UnitName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    BaseQuantity = table.Column<decimal>(type: "decimal(18,4)", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    BatchNo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BusinessId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    CreatedBy = table.Column<int>(type: "int", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReturnNoteItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReturnNoteItems_ReturnNotes_ReturnNoteId",
                        column: x => x.ReturnNoteId,
                        principalTable: "ReturnNotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "idx_returnnoteitems_branchid",
                table: "ReturnNoteItems",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_returnnoteitems_business_branch",
                table: "ReturnNoteItems",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_returnnoteitems_businessid",
                table: "ReturnNoteItems",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnNoteItems_ReturnNoteId",
                table: "ReturnNoteItems",
                column: "ReturnNoteId");

            migrationBuilder.CreateIndex(
                name: "idx_returnnotes_branchid",
                table: "ReturnNotes",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "idx_returnnotes_business_branch",
                table: "ReturnNotes",
                columns: new[] { "BusinessId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "idx_returnnotes_businessid",
                table: "ReturnNotes",
                column: "BusinessId");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnNotes_BusinessId_BranchId_ReturnNo",
                table: "ReturnNotes",
                columns: new[] { "BusinessId", "BranchId", "ReturnNo" },
                unique: true,
                filter: "[IsDeleted] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ReturnNotes_BusinessId_BranchId_Type_ReturnDate",
                table: "ReturnNotes",
                columns: new[] { "BusinessId", "BranchId", "Type", "ReturnDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ReturnNotes_BusinessId_BranchId_Type_SourceId",
                table: "ReturnNotes",
                columns: new[] { "BusinessId", "BranchId", "Type", "SourceId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReturnNoteItems");

            migrationBuilder.DropTable(
                name: "ReturnNotes");
        }
    }
}
