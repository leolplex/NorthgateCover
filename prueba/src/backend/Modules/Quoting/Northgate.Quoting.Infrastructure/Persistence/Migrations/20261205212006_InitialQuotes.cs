using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Northgate.Quoting.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialQuotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Quotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BusinessName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    BusinessType = table.Column<string>(type: "TEXT", nullable: false),
                    InsuredValue = table.Column<long>(type: "INTEGER", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    TermEndDate = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    BasePremium = table.Column<long>(type: "INTEGER", nullable: false),
                    LargeValueLoading = table.Column<long>(type: "INTEGER", nullable: false),
                    MinimumAdjustment = table.Column<long>(type: "INTEGER", nullable: false),
                    AnnualPremium = table.Column<long>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "TEXT", nullable: false),
                    CreatedOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    ValidUntil = table.Column<DateOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Quotes", x => x.Id);
                });

            // Saved quotes never change (FR-012, EC-014; data-model.md Immutability).
            migrationBuilder.Sql(
                "CREATE TRIGGER Quotes_NoUpdate BEFORE UPDATE ON Quotes " +
                "BEGIN SELECT RAISE(ABORT, 'Quotes are immutable'); END;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS Quotes_NoUpdate;");

            migrationBuilder.DropTable(
                name: "Quotes");
        }
    }
}
