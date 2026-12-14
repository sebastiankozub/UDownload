using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReelNest.Api.Profiles.Migrations
{
    /// <inheritdoc />
    public partial class ProfileTheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "theme_id",
                table: "profiles_profile",
                type: "TEXT",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "theme_id",
                table: "profiles_profile");
        }
    }
}
