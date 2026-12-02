using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EfPractices.Migrations.SqlServer.Migrations
{
    /// <summary>
    /// Practice 19: a CUSTOM migration. Created with
    ///   dotnet ef migrations add AddBookSummaryView -p src/EfPractices.Migrations.SqlServer
    /// EF generated empty Up/Down (views are not part of the diff), so we wrote the SQL by hand.
    /// Rule: Down must undo exactly what Up did.
    /// </summary>
    public partial class AddBookSummaryView : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE VIEW vw_BookSummaries AS
                SELECT b."Id"            AS "BookId",
                       b."Title"         AS "Title",
                       a."Name"          AS "AuthorName",
                       COUNT(r."Id")     AS "ReviewCount",
                       AVG(CAST(r."Rating" AS FLOAT)) AS "AverageRating"
                FROM "Books" b
                JOIN "Authors" a ON a."Id" = b."AuthorId"
                LEFT JOIN "Reviews" r ON r."BookId" = b."Id"
                WHERE b."IsDeleted" = 0
                GROUP BY b."Id", b."Title", a."Name";
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW vw_BookSummaries;");
        }
    }
}
