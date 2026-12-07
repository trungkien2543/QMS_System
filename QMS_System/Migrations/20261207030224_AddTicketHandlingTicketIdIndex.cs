using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketHandlingTicketIdIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_TicketHandling_TicketId_Id",
                table: "TicketHandling",
                columns: new[] { "TicketId", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TicketHandling_TicketId_Id",
                table: "TicketHandling");
        }
    }
}
