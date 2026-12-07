using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Northgate.Quoting.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QuoteReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuoteReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    QuoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    Decision = table.Column<string>(type: "TEXT", nullable: false),
                    ReviewerName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Reason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    ReviewedOn = table.Column<DateOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuoteReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuoteReviews_Quotes_QuoteId",
                        column: x => x.QuoteId,
                        principalTable: "Quotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuoteReviews_QuoteId",
                table: "QuoteReviews",
                column: "QuoteId",
                unique: true);

            // A review never changes and is never removed (008:FR-003, constitution Principle IV).
            migrationBuilder.Sql(
                "CREATE TRIGGER QuoteReviews_NoUpdate BEFORE UPDATE ON QuoteReviews " +
                "BEGIN SELECT RAISE(ABORT, 'Quote reviews are immutable'); END;");
            migrationBuilder.Sql(
                "CREATE TRIGGER QuoteReviews_NoDelete BEFORE DELETE ON QuoteReviews " +
                "BEGIN SELECT RAISE(ABORT, 'Quote reviews are immutable'); END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS QuoteReviews_NoDelete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS QuoteReviews_NoUpdate;");

            migrationBuilder.DropTable(
                name: "QuoteReviews");
        }
    }
}
