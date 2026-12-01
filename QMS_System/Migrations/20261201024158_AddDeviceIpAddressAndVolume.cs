using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceIpAddressAndVolume : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IpAddress",
                table: "Devices",
                type: "character varying(45)",
                maxLength: 45,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Volume",
                table: "Devices",
                type: "integer",
                nullable: false,
                defaultValue: 50);

            migrationBuilder.CreateIndex(
                name: "IX_Devices_IpAddress",
                table: "Devices",
                column: "IpAddress");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Device_Volume",
                table: "Devices",
                sql: "\"Volume\" BETWEEN 0 AND 100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Devices_IpAddress",
                table: "Devices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Device_Volume",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "IpAddress",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "Volume",
                table: "Devices");
        }
    }
}
