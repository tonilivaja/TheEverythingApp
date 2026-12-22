using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheEverythingApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHabitSortOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "Habits",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "Habits");
        }
    }
}
