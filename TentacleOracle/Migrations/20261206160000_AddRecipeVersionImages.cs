using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TentacleOracle.Data;

#nullable disable

namespace TentacleOracle.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261206160000_AddRecipeVersionImages")]
public partial class AddRecipeVersionImages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RecipeVersionImages",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                StorageKey = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                FileName = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                Extension = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                SizeBytes = table.Column<long>(type: "INTEGER", nullable: false),
                RecipeVersionId = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RecipeVersionImages", image => image.Id);
                table.ForeignKey(
                    name: "FK_RecipeVersionImages_RecipeVersions_RecipeVersionId",
                    column: image => image.RecipeVersionId,
                    principalTable: "RecipeVersions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RecipeVersionImages_RecipeVersionId",
            table: "RecipeVersionImages",
            column: "RecipeVersionId");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "RecipeVersionImages");
}

