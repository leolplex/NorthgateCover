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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QuoteReviewRequirements");
        }
    }
}
