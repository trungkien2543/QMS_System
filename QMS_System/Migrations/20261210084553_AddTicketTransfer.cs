using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketTransfer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TicketTransfers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RespondedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RejectReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TicketId = table.Column<long>(type: "bigint", nullable: false),
                    FromHandlingId = table.Column<long>(type: "bigint", nullable: false),
                    FromCounterCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ToCounterCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequestedByAccountId = table.Column<int>(type: "integer", nullable: false),
                    RespondedByAccountId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketTransfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TicketTransfers_Accounts_RequestedByAccountId",
                        column: x => x.RequestedByAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TicketTransfers_Accounts_RespondedByAccountId",
                        column: x => x.RespondedByAccountId,
                        principalTable: "Accounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TicketTransfers_Counters_FromCounterCode",
                        column: x => x.FromCounterCode,
                        principalTable: "Counters",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TicketTransfers_Counters_ToCounterCode",
                        column: x => x.ToCounterCode,
                        principalTable: "Counters",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TicketTransfers_TicketHandling_FromHandlingId",
                        column: x => x.FromHandlingId,
                        principalTable: "TicketHandling",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TicketTransfers_Tickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "Tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TicketTransfers_FromCounterCode",
                table: "TicketTransfers",
                column: "FromCounterCode");

            migrationBuilder.CreateIndex(
                name: "IX_TicketTransfers_FromHandlingId",
                table: "TicketTransfers",
                column: "FromHandlingId");

            migrationBuilder.CreateIndex(
                name: "IX_TicketTransfers_RequestedByAccountId",
                table: "TicketTransfers",
                column: "RequestedByAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_TicketTransfers_RespondedByAccountId",
                table: "TicketTransfers",
                column: "RespondedByAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_TicketTransfers_Status_ExpiresAt",
                table: "TicketTransfers",
                columns: new[] { "Status", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_TicketTransfers_TicketId",
                table: "TicketTransfers",
                column: "TicketId",
                unique: true,
                filter: "\"Status\" = 0");

            migrationBuilder.CreateIndex(
                name: "IX_TicketTransfers_ToCounterCode_Status",
                table: "TicketTransfers",
                columns: new[] { "ToCounterCode", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TicketTransfers");
        }
    }
}
