using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TentacleOracle.Migrations
{
    /// <inheritdoc />
    public partial class AddDishHealthRating : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "HealthRating",
                table: "Dishes",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HealthRating",
                table: "Dishes");
        }
    }
}
