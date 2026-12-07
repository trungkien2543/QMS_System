using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AccountMultipleCounters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.CreateTable(
                name: "AccountCounter",
                columns: table => new
                {
                    AccountsId = table.Column<int>(type: "integer", nullable: false),
                    CountersCode = table.Column<string>(type: "character varying(50)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountCounter", x => new { x.AccountsId, x.CountersCode });
                    table.ForeignKey(
                        name: "FK_AccountCounter_Accounts_AccountsId",
                        column: x => x.AccountsId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AccountCounter_Counters_CountersCode",
                        column: x => x.CountersCode,
                        principalTable: "Counters",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountCounter_CountersCode",
                table: "AccountCounter",
                column: "CountersCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountCounter");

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
    }
}
