using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using tsa.Data;

#nullable disable

namespace tsa.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261229220000_AddUniqueExternalId")]
    public partial class AddUniqueExternalId : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_JobListings_ExternalId",
                table: "JobListings",
                column: "ExternalId",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JobListings_ExternalId",
                table: "JobListings");
        }
    }
}
