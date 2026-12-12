using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerInfoForFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TicketFeedbacks_TicketHandling_TicketHandlingId",
                table: "TicketFeedbacks");

            migrationBuilder.DropIndex(
                name: "IX_TicketFeedbacks_TicketHandlingId",
                table: "TicketFeedbacks");

            migrationBuilder.AlterColumn<long>(
                name: "TicketHandlingId",
                table: "TicketFeedbacks",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<string>(
                name: "CounterCode",
                table: "TicketFeedbacks",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "TicketFeedbacks",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CustomerPhone",
                table: "TicketFeedbacks",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OtherComment",
                table: "TicketFeedbacks",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ServiceDate",
                table: "TicketFeedbacks",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "TicketNumber",
                table: "TicketFeedbacks",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UnitCode",
                table: "TicketFeedbacks",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_TicketFeedbacks_CounterCode",
                table: "TicketFeedbacks",
                column: "CounterCode");

            migrationBuilder.CreateIndex(
                name: "IX_TicketFeedbacks_CreatedAt",
                table: "TicketFeedbacks",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_TicketFeedbacks_TicketHandlingId",
                table: "TicketFeedbacks",
                column: "TicketHandlingId",
                unique: true,
                filter: "\"TicketHandlingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TicketFeedbacks_UnitCode_TicketNumber_ServiceDate",
                table: "TicketFeedbacks",
                columns: new[] { "UnitCode", "TicketNumber", "ServiceDate" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TicketFeedbacks_Counters_CounterCode",
                table: "TicketFeedbacks",
                column: "CounterCode",
                principalTable: "Counters",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TicketFeedbacks_TicketHandling_TicketHandlingId",
                table: "TicketFeedbacks",
                column: "TicketHandlingId",
                principalTable: "TicketHandling",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_TicketFeedbacks_Units_UnitCode",
                table: "TicketFeedbacks",
                column: "UnitCode",
                principalTable: "Units",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TicketFeedbacks_Counters_CounterCode",
                table: "TicketFeedbacks");

            migrationBuilder.DropForeignKey(
                name: "FK_TicketFeedbacks_TicketHandling_TicketHandlingId",
                table: "TicketFeedbacks");

            migrationBuilder.DropForeignKey(
                name: "FK_TicketFeedbacks_Units_UnitCode",
                table: "TicketFeedbacks");

            migrationBuilder.DropIndex(
                name: "IX_TicketFeedbacks_CounterCode",
                table: "TicketFeedbacks");

            migrationBuilder.DropIndex(
                name: "IX_TicketFeedbacks_CreatedAt",
                table: "TicketFeedbacks");

            migrationBuilder.DropIndex(
                name: "IX_TicketFeedbacks_TicketHandlingId",
                table: "TicketFeedbacks");

            migrationBuilder.DropIndex(
                name: "IX_TicketFeedbacks_UnitCode_TicketNumber_ServiceDate",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "CounterCode",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "CustomerName",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "CustomerPhone",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "OtherComment",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "ServiceDate",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "TicketNumber",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "UnitCode",
                table: "TicketFeedbacks");

            migrationBuilder.AlterColumn<long>(
                name: "TicketHandlingId",
                table: "TicketFeedbacks",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TicketFeedbacks_TicketHandlingId",
                table: "TicketFeedbacks",
                column: "TicketHandlingId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TicketFeedbacks_TicketHandling_TicketHandlingId",
                table: "TicketFeedbacks",
                column: "TicketHandlingId",
                principalTable: "TicketHandling",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
