using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccessHub.Alarm.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecentDenialsAgeIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_recent_denials_occurred_at",
                schema: "alarm",
                table: "recent_denials",
                column: "occurred_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_recent_denials_occurred_at",
                schema: "alarm",
                table: "recent_denials");
        }
    }
}
