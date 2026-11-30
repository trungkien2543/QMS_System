using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddCounterForAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CounterCode",
                table: "Accounts",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_CounterCode",
                table: "Accounts",
                column: "CounterCode");

            migrationBuilder.AddForeignKey(
                name: "FK_Accounts_Counters_CounterCode",
                table: "Accounts",
                column: "CounterCode",
                principalTable: "Counters",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accounts_Counters_CounterCode",
                table: "Accounts");

            migrationBuilder.DropIndex(
                name: "IX_Accounts_CounterCode",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "CounterCode",
                table: "Accounts");
        }
    }
}
