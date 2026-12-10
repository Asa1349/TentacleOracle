using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TentacleOracle.Migrations
{
    /// <inheritdoc />
    public partial class StoreDishRatingsAsJson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Populate the new column before EF rebuilds Dishes to drop the legacy columns.
            migrationBuilder.Sql("""
                                 ALTER TABLE "Dishes" ADD COLUMN "Ratings" TEXT NOT NULL DEFAULT '[]';
                                 UPDATE "Dishes" SET "Ratings" = json_array("RatingA", "RatingR");
                                 """);

            migrationBuilder.DropColumn(
                name: "RatingA",
                table: "Dishes");

            migrationBuilder.DropColumn(
                name: "RatingR",
                table: "Dishes");


            migrationBuilder.AddColumn<int>(
                name: "RatingFieldCount",
                table: "AppSettings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 2);

            migrationBuilder.AddColumn<string>(
                name: "RatingName1",
                table: "AppSettings",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "Rating A");

            migrationBuilder.AddColumn<string>(
                name: "RatingName2",
                table: "AppSettings",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "Rating B");

            migrationBuilder.AddColumn<string>(
                name: "RatingName3",
                table: "AppSettings",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "Rating C");

            migrationBuilder.AddColumn<string>(
                name: "RatingName4",
                table: "AppSettings",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "Rating D");

            migrationBuilder.UpdateData(
                table: "AppSettings",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "RatingFieldCount", "RatingName1", "RatingName2", "RatingName3", "RatingName4" },
                values: new object[] { 2, "Rating A", "Rating B", "Rating C", "Rating D" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Ratings",
                table: "Dishes");

            migrationBuilder.DropColumn(
                name: "RatingFieldCount",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "RatingName1",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "RatingName2",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "RatingName3",
                table: "AppSettings");

            migrationBuilder.DropColumn(
                name: "RatingName4",
                table: "AppSettings");

            migrationBuilder.AddColumn<int>(
                name: "RatingA",
                table: "Dishes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RatingR",
                table: "Dishes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }
    }
}
