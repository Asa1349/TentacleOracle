using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TentacleOracle.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureIndividualRatingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 ALTER TABLE "AppSettings" ADD COLUMN "RatingFieldEnabled" TEXT NOT NULL
                                     DEFAULT '[true,true,false,false]';
                                 UPDATE "AppSettings" SET "RatingFieldEnabled" = json_array(
                                     json(CASE WHEN "RatingFieldCount" >= 1 THEN 'true' ELSE 'false' END),
                                     json(CASE WHEN "RatingFieldCount" >= 2 THEN 'true' ELSE 'false' END),
                                     json(CASE WHEN "RatingFieldCount" >= 3 THEN 'true' ELSE 'false' END),
                                     json(CASE WHEN "RatingFieldCount" >= 4 THEN 'true' ELSE 'false' END));
                                 ALTER TABLE "AppSettings" DROP COLUMN "RatingFieldCount";
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                                 ALTER TABLE "AppSettings" ADD COLUMN "RatingFieldCount" INTEGER NOT NULL DEFAULT 2;
                                 UPDATE "AppSettings" SET "RatingFieldCount" =
                                     coalesce(json_extract("RatingFieldEnabled", '$[0]'), 0) +
                                     coalesce(json_extract("RatingFieldEnabled", '$[1]'), 0) +
                                     coalesce(json_extract("RatingFieldEnabled", '$[2]'), 0) +
                                     coalesce(json_extract("RatingFieldEnabled", '$[3]'), 0);
                                 ALTER TABLE "AppSettings" DROP COLUMN "RatingFieldEnabled";
                                 """);
        }
    }
}
