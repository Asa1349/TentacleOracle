using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TentacleOracle.Migrations
{
    /// <inheritdoc />
    public partial class AddDishNutritionTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NutritionTags",
                table: "Dishes",
                type: "TEXT",
                nullable: false,
                defaultValueSql: "'[]'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NutritionTags",
                table: "Dishes");
        }
    }
}
