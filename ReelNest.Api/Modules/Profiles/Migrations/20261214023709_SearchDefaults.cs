using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReelNest.Api.Profiles.Migrations
{
    /// <inheritdoc />
    public partial class SearchDefaults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "search_features",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "search_length",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "search_order",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "search_uploaded",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sort_direction",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sort_key",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "search_features",
                table: "profiles_profile");

            migrationBuilder.DropColumn(
                name: "search_length",
                table: "profiles_profile");

            migrationBuilder.DropColumn(
                name: "search_order",
                table: "profiles_profile");

            migrationBuilder.DropColumn(
                name: "search_uploaded",
                table: "profiles_profile");

            migrationBuilder.DropColumn(
                name: "sort_direction",
                table: "profiles_profile");

            migrationBuilder.DropColumn(
                name: "sort_key",
                table: "profiles_profile");
        }
    }
}
