using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AeroUrl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceOwnerIndexWithOwnerAndId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_short_urls_owner_id",
                table: "short_urls");

            migrationBuilder.CreateIndex(
                name: "ix_short_urls_owner_id_id",
                table: "short_urls",
                columns: new[] { "owner_id", "id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_short_urls_owner_id_id",
                table: "short_urls");

            migrationBuilder.CreateIndex(
                name: "ix_short_urls_owner_id",
                table: "short_urls",
                column: "owner_id");
        }
    }
}