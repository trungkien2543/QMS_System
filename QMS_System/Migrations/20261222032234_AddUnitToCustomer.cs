using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddUnitToCustomer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UnitCode",
                table: "Customers",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Customers_UnitCode",
                table: "Customers",
                column: "UnitCode");

            migrationBuilder.AddForeignKey(
                name: "FK_Customers_Units_UnitCode",
                table: "Customers",
                column: "UnitCode",
                principalTable: "Units",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Customers_Units_UnitCode",
                table: "Customers");

            migrationBuilder.DropIndex(
                name: "IX_Customers_UnitCode",
                table: "Customers");

            migrationBuilder.DropColumn(
                name: "UnitCode",
                table: "Customers");
        }
    }
}
