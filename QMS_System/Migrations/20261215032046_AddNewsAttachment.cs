using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace QMS_System.Migrations
{
    /// <inheritdoc />
    public partial class AddNewsAttachment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Attachments",
                table: "News");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ExpiredAt",
                table: "News",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAt",
                table: "News",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "UpdatedByAccountId",
                table: "News",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NewsAttachments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    NewsId = table.Column<int>(type: "integer", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Size = table.Column<int>(type: "integer", nullable: false),
                    Data = table.Column<byte[]>(type: "bytea", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewsAttachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NewsAttachments_News_NewsId",
                        column: x => x.NewsId,
                        principalTable: "News",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_News_UpdatedByAccountId",
                table: "News",
                column: "UpdatedByAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_NewsAttachments_NewsId",
                table: "NewsAttachments",
                column: "NewsId");

            migrationBuilder.AddForeignKey(
                name: "FK_News_Accounts_UpdatedByAccountId",
                table: "News",
                column: "UpdatedByAccountId",
                principalTable: "Accounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_News_Accounts_UpdatedByAccountId",
                table: "News");

            migrationBuilder.DropTable(
                name: "NewsAttachments");

            migrationBuilder.DropIndex(
                name: "IX_News_UpdatedByAccountId",
                table: "News");

            migrationBuilder.DropColumn(
                name: "ExpiredAt",
                table: "News");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "News");

            migrationBuilder.DropColumn(
                name: "UpdatedByAccountId",
                table: "News");

            migrationBuilder.AddColumn<List<byte[]>>(
                name: "Attachments",
                table: "News",
                type: "bytea[]",
                nullable: false);
        }
    }
}
