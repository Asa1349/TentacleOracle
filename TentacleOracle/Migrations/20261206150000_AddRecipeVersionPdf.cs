using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TentacleOracle.Data;

#nullable disable

namespace TentacleOracle.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261206150000_AddRecipeVersionPdf")]
public partial class AddRecipeVersionPdf : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "PdfStorageKey",
            table: "RecipeVersions",
            type: "TEXT",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "PdfFileName",
            table: "RecipeVersions",
            type: "TEXT",
            maxLength: 255,
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "PdfSizeBytes",
            table: "RecipeVersions",
            type: "INTEGER",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "PdfStorageKey", table: "RecipeVersions");
        migrationBuilder.DropColumn(name: "PdfFileName", table: "RecipeVersions");
        migrationBuilder.DropColumn(name: "PdfSizeBytes", table: "RecipeVersions");
    }
}
