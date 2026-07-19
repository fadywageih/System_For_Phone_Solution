using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace System_For_Phone.Migrations
{
    /// <inheritdoc />
    public partial class AddExpenseIdToSalary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ExpenseId",
                table: "Salaries",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Salaries_ExpenseId",
                table: "Salaries",
                column: "ExpenseId");

            migrationBuilder.AddForeignKey(
                name: "FK_Salaries_Expenses_ExpenseId",
                table: "Salaries",
                column: "ExpenseId",
                principalTable: "Expenses",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Salaries_Expenses_ExpenseId",
                table: "Salaries");

            migrationBuilder.DropIndex(
                name: "IX_Salaries_ExpenseId",
                table: "Salaries");

            migrationBuilder.DropColumn(
                name: "ExpenseId",
                table: "Salaries");
        }
    }
}
