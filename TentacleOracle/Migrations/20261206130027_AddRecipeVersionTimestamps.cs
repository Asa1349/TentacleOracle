using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TentacleOracle.Migrations
{
    /// <inheritdoc />
    public partial class AddRecipeVersionTimestamps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ef_temp_RecipeVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Ingredients = table.Column<string>(type: "TEXT", nullable: false),
                    Instructions = table.Column<string>(type: "TEXT", nullable: false),
                    RecipeId = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false,
                        defaultValueSql: "CURRENT_TIMESTAMP"),
                    LastEditedAt = table.Column<DateTime>(type: "TEXT", nullable: false,
                        defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeVersions", version => version.Id);
                    table.ForeignKey(
                        name: "FK_RecipeVersions_Recipes_RecipeId",
                        column: version => version.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO ef_temp_RecipeVersions (Id, Name, Ingredients, Instructions, RecipeId)
                SELECT Id, Name, Ingredients, Instructions, RecipeId FROM RecipeVersions;
                """);

            migrationBuilder.DropTable(name: "RecipeVersions");
            migrationBuilder.RenameTable(name: "ef_temp_RecipeVersions", newName: "RecipeVersions");
            migrationBuilder.CreateIndex(
                name: "IX_RecipeVersions_RecipeId",
                table: "RecipeVersions",
                column: "RecipeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ef_temp_RecipeVersions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Ingredients = table.Column<string>(type: "TEXT", nullable: false),
                    Instructions = table.Column<string>(type: "TEXT", nullable: false),
                    RecipeId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecipeVersions", version => version.Id);
                    table.ForeignKey(
                        name: "FK_RecipeVersions_Recipes_RecipeId",
                        column: version => version.RecipeId,
                        principalTable: "Recipes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO ef_temp_RecipeVersions (Id, Name, Ingredients, Instructions, RecipeId)
                SELECT Id, Name, Ingredients, Instructions, RecipeId FROM RecipeVersions;
                """);

            migrationBuilder.DropTable(name: "RecipeVersions");
            migrationBuilder.RenameTable(name: "ef_temp_RecipeVersions", newName: "RecipeVersions");
            migrationBuilder.CreateIndex(
                name: "IX_RecipeVersions_RecipeId",
                table: "RecipeVersions",
                column: "RecipeId");
        }
    }
}
