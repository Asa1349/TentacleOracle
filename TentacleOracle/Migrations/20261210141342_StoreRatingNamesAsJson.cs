using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TentacleOracle.Migrations
{
    /// <inheritdoc />
    public partial class StoreRatingNamesAsJson : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 ALTER TABLE "AppSettings" ADD COLUMN "RatingNames" TEXT NOT NULL
                                     DEFAULT '["Rating A","Rating B","Rating C","Rating D"]';
                                 UPDATE "AppSettings"
                                 SET "RatingNames" = json_array("RatingName1", "RatingName2", "RatingName3", "RatingName4");
                                 ALTER TABLE "AppSettings" DROP COLUMN "RatingName1";
                                 ALTER TABLE "AppSettings" DROP COLUMN "RatingName2";
                                 ALTER TABLE "AppSettings" DROP COLUMN "RatingName3";
                                 ALTER TABLE "AppSettings" DROP COLUMN "RatingName4";
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 ALTER TABLE "AppSettings" ADD COLUMN "RatingName1" TEXT NOT NULL DEFAULT 'Rating A';
                                 ALTER TABLE "AppSettings" ADD COLUMN "RatingName2" TEXT NOT NULL DEFAULT 'Rating B';
                                 ALTER TABLE "AppSettings" ADD COLUMN "RatingName3" TEXT NOT NULL DEFAULT 'Rating C';
                                 ALTER TABLE "AppSettings" ADD COLUMN "RatingName4" TEXT NOT NULL DEFAULT 'Rating D';
                                 UPDATE "AppSettings" SET
                                     "RatingName1" = coalesce(json_extract("RatingNames", '$[0]'), 'Rating A'),
                                     "RatingName2" = coalesce(json_extract("RatingNames", '$[1]'), 'Rating B'),
                                     "RatingName3" = coalesce(json_extract("RatingNames", '$[2]'), 'Rating C'),
                                     "RatingName4" = coalesce(json_extract("RatingNames", '$[3]'), 'Rating D');
                                 ALTER TABLE "AppSettings" DROP COLUMN "RatingNames";
                                 """);
        }
    }
}
