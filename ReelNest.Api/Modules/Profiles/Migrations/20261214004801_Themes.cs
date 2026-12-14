using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ReelNest.Api.Profiles.Migrations
{
    /// <inheritdoc />
    public partial class Themes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "profiles_theme",
                columns: table => new
                {
                    id = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    name_key = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    primary_colour = table.Column<string>(type: "TEXT", maxLength: 7, nullable: false),
                    tertiary_colour = table.Column<string>(type: "TEXT", maxLength: 7, nullable: false),
                    built_in = table.Column<bool>(type: "INTEGER", nullable: false),
                    enabled = table.Column<bool>(type: "INTEGER", nullable: false),
                    is_default = table.Column<bool>(type: "INTEGER", nullable: false),
                    created_at = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_profiles_theme", x => x.id);
                });

            migrationBuilder.InsertData(
                table: "profiles_theme",
                columns: new[] { "id", "built_in", "created_at", "enabled", "is_default", "name", "name_key", "primary_colour", "tertiary_colour" },
                values: new object[,]
                {
                    { "azure", true, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, false, "Azure", "azure", "#0080ff", "#0000ff" },
                    { "green", true, new DateTime(2026, 1, 1, 0, 0, 1, 0, DateTimeKind.Utc), true, false, "Green", "green", "#00ff00", "#00ffff" },
                    { "orange", true, new DateTime(2026, 1, 1, 0, 0, 4, 0, DateTimeKind.Utc), true, false, "Orange", "orange", "#ff8000", "#ffff00" },
                    { "rose", true, new DateTime(2026, 1, 1, 0, 0, 2, 0, DateTimeKind.Utc), true, false, "Rose", "rose", "#ff0080", "#ff0000" },
                    { "violet", true, new DateTime(2026, 1, 1, 0, 0, 3, 0, DateTimeKind.Utc), true, false, "Violet", "violet", "#8000ff", "#ff00ff" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_profiles_theme_name",
                table: "profiles_theme",
                column: "name_key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "profiles_theme");
        }
    }
}
