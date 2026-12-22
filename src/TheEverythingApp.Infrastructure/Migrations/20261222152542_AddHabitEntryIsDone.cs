using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheEverythingApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHabitEntryIsDone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDone",
                table: "HabitEntries",
                type: "boolean",
                nullable: false,
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDone",
                table: "HabitEntries");
        }
    }
}
