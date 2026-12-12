using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedbackTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Comment",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "FacilitiesRating",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "OverallSatisfactionRating",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "ProcessingTimeRating",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "StaffAttitudeRating",
                table: "TicketFeedbacks");

            migrationBuilder.AddColumn<string>(
                name: "TemplateCode",
                table: "TicketFeedbacks",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TemplateName",
                table: "TicketFeedbacks",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "FeedbackAnswers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TicketFeedbackId = table.Column<long>(type: "bigint", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    QuestionType = table.Column<int>(type: "integer", nullable: false),
                    QuestionContent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SelectedOption = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    TextValue = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    StarValue = table.Column<byte>(type: "smallint", nullable: true),
                    MaxStars = table.Column<byte>(type: "smallint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedbackAnswers_TicketFeedbacks_TicketFeedbackId",
                        column: x => x.TicketFeedbackId,
                        principalTable: "TicketFeedbacks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackTemplates",
                columns: table => new
                {
                    Code = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackTemplates", x => x.Code);
                    table.ForeignKey(
                        name: "FK_FeedbackTemplates_Units_UnitCode",
                        column: x => x.UnitCode,
                        principalTable: "Units",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackQuestions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TemplateCode = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Content = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    MaxLength = table.Column<int>(type: "integer", nullable: true),
                    MaxStars = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackQuestions", x => x.Id);
                    table.CheckConstraint("CK_FeedbackQuestion_MaxStars", "\"MaxStars\" IS NULL OR \"MaxStars\" BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_FeedbackQuestions_FeedbackTemplates_TemplateCode",
                        column: x => x.TemplateCode,
                        principalTable: "FeedbackTemplates",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackSettings",
                columns: table => new
                {
                    UnitCode = table.Column<string>(type: "character varying(50)", nullable: false),
                    TemplateCode = table.Column<string>(type: "character varying(256)", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackSettings", x => x.UnitCode);
                    table.ForeignKey(
                        name: "FK_FeedbackSettings_FeedbackTemplates_TemplateCode",
                        column: x => x.TemplateCode,
                        principalTable: "FeedbackTemplates",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FeedbackSettings_Units_UnitCode",
                        column: x => x.UnitCode,
                        principalTable: "Units",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FeedbackQuestionOptions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QuestionId = table.Column<long>(type: "bigint", nullable: false),
                    Order = table.Column<int>(type: "integer", nullable: false),
                    Content = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeedbackQuestionOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FeedbackQuestionOptions_FeedbackQuestions_QuestionId",
                        column: x => x.QuestionId,
                        principalTable: "FeedbackQuestions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackAnswers_TicketFeedbackId_Order",
                table: "FeedbackAnswers",
                columns: new[] { "TicketFeedbackId", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackQuestionOptions_QuestionId",
                table: "FeedbackQuestionOptions",
                column: "QuestionId");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackQuestions_TemplateCode_Order",
                table: "FeedbackQuestions",
                columns: new[] { "TemplateCode", "Order" });

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackSettings_TemplateCode",
                table: "FeedbackSettings",
                column: "TemplateCode");

            migrationBuilder.CreateIndex(
                name: "IX_FeedbackTemplates_UnitCode",
                table: "FeedbackTemplates",
                column: "UnitCode");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FeedbackAnswers");

            migrationBuilder.DropTable(
                name: "FeedbackQuestionOptions");

            migrationBuilder.DropTable(
                name: "FeedbackSettings");

            migrationBuilder.DropTable(
                name: "FeedbackQuestions");

            migrationBuilder.DropTable(
                name: "FeedbackTemplates");

            migrationBuilder.DropColumn(
                name: "TemplateCode",
                table: "TicketFeedbacks");

            migrationBuilder.DropColumn(
                name: "TemplateName",
                table: "TicketFeedbacks");

            migrationBuilder.AddColumn<string>(
                name: "Comment",
                table: "TicketFeedbacks",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "FacilitiesRating",
                table: "TicketFeedbacks",
                type: "smallint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<byte>(
                name: "OverallSatisfactionRating",
                table: "TicketFeedbacks",
                type: "smallint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<byte>(
                name: "ProcessingTimeRating",
                table: "TicketFeedbacks",
                type: "smallint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.AddColumn<byte>(
                name: "StaffAttitudeRating",
                table: "TicketFeedbacks",
                type: "smallint",
                nullable: false,
                defaultValue: (byte)0);
        }
    }
}
