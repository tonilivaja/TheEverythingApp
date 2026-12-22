using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TheEverythingApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHabitGoalsAndLabels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GoalDirection",
                table: "Habits",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "AtLeast");

            migrationBuilder.AddColumn<bool>(
                name: "UsesLabels",
                table: "Habits",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "WeeklyGoalDays",
                table: "Habits",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<List<string>>(
                name: "Labels",
                table: "HabitEntries",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'::text[]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GoalDirection",
                table: "Habits");

            migrationBuilder.DropColumn(
                name: "UsesLabels",
                table: "Habits");

            migrationBuilder.DropColumn(
                name: "WeeklyGoalDays",
                table: "Habits");

            migrationBuilder.DropColumn(
                name: "Labels",
                table: "HabitEntries");
        }
    }
}
