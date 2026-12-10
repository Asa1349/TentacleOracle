using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TentacleOracle.Migrations
{
    /// <inheritdoc />
    public partial class AddDishDietaryPatterns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DietaryPatterns",
                table: "Dishes",
                type: "TEXT",
                nullable: false,
                defaultValueSql: "'[]'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DietaryPatterns",
                table: "Dishes");
        }
    }
}
