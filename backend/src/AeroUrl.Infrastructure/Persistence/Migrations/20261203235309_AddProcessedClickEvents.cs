using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AeroUrl.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProcessedClickEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "processed_click_events",
                columns: table => new
                {
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_processed_click_events", x => x.event_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_processed_click_events_processed_at",
                table: "processed_click_events",
                column: "processed_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "processed_click_events");
        }
    }
}