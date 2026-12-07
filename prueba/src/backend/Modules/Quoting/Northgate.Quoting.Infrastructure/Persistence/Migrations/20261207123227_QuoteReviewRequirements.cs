using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Northgate.Quoting.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QuoteReviewRequirements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QuoteReviewRequirements",
                columns: table => new
                {
                    QuoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    Threshold = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuoteReviewRequirements", x => x.QuoteId);
                    table.ForeignKey(
                        name: "FK_QuoteReviewRequirements_Quotes_QuoteId",
                        column: x => x.QuoteId,
                        principalTable: "Quotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // A review requirement is saved with its quote and never changes (008:FR-001, FR-003).
            migrationBuilder.Sql(
                "CREATE TRIGGER QuoteReviewRequirements_NoUpdate BEFORE UPDATE ON QuoteReviewRequirements " +
                "BEGIN SELECT RAISE(ABORT, 'Quote review requirements are immutable'); END;");
            migrationBuilder.Sql(
                "CREATE TRIGGER QuoteReviewRequirements_NoDelete BEFORE DELETE ON QuoteReviewRequirements " +
                "BEGIN SELECT RAISE(ABORT, 'Quote review requirements are immutable'); END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS QuoteReviewRequirements_NoDelete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS QuoteReviewRequirements_NoUpdate;");

            migrationBuilder.DropTable(
                name: "QuoteReviewRequirements");
        }
    }
}
