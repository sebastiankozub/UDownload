using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReelNest.Api.Profiles.Migrations
{
    /// <inheritdoc />
    public partial class ProfileDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "container",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "download_kind",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "max_height",
                table: "profiles_profile",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "container",
                table: "profiles_profile");

            migrationBuilder.DropColumn(
                name: "download_kind",
                table: "profiles_profile");

            migrationBuilder.DropColumn(
                name: "max_height",
                table: "profiles_profile");
        }
    }
}
