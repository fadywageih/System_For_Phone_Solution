using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace System_For_Phone.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceToInventoryMovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TotalAmount",
                table: "InventoryMovements",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "UnitPrice",
                table: "InventoryMovements",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TotalAmount",
                table: "InventoryMovements");

            migrationBuilder.DropColumn(
                name: "UnitPrice",
                table: "InventoryMovements");
        }
    }
}
