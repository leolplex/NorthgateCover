using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Northgate.Policy.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CancelOnce : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_PremiumMovements_PolicyId_Cancellation",
                table: "PremiumMovements",
                column: "PolicyId",
                unique: true,
                filter: "\"Type\" = 'CANCELLATION'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PremiumMovements_PolicyId_Cancellation",
                table: "PremiumMovements");
        }
    }
}
