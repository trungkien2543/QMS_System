using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddTicketNumberingRule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TicketNumberingRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Scope = table.Column<int>(type: "integer", nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    ServiceCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CodeSource = table.Column<int>(type: "integer", nullable: false),
                    ManualCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    CodePosition = table.Column<int>(type: "integer", nullable: false),
                    StartNumber = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketNumberingRules", x => x.Id);
                    table.CheckConstraint("CK_TicketNumberingRule_CodeSource", "(\"CodeSource\" = 1 AND \"ManualCode\" IS NOT NULL) OR (\"CodeSource\" = 0 AND \"ManualCode\" IS NULL)");
                    table.CheckConstraint("CK_TicketNumberingRule_Scope", "(\"Scope\" = 0 AND \"UnitCode\" IS NOT NULL AND \"ServiceCode\" IS NULL) OR (\"Scope\" = 1 AND \"ServiceCode\" IS NOT NULL AND \"UnitCode\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_TicketNumberingRules_Services_ServiceCode",
                        column: x => x.ServiceCode,
                        principalTable: "Services",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TicketNumberingRules_Units_UnitCode",
                        column: x => x.UnitCode,
                        principalTable: "Units",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TicketSequences",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RuleId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastNumber = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketSequences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TicketSequences_TicketNumberingRules_RuleId",
                        column: x => x.RuleId,
                        principalTable: "TicketNumberingRules",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TicketNumberingRules_ServiceCode",
                table: "TicketNumberingRules",
                column: "ServiceCode",
                unique: true,
                filter: "\"ServiceCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TicketNumberingRules_UnitCode",
                table: "TicketNumberingRules",
                column: "UnitCode",
                unique: true,
                filter: "\"UnitCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TicketSequences_RuleId_Date",
                table: "TicketSequences",
                columns: new[] { "RuleId", "Date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TicketSequences");

            migrationBuilder.DropTable(
                name: "TicketNumberingRules");
        }
    }
}
