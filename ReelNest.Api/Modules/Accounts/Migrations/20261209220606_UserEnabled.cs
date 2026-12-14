using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReelNest.Api.Accounts.Migrations
{
    /// <inheritdoc />
    public partial class UserEnabled : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "enabled",
                table: "accounts_user",
                type: "INTEGER",
                nullable: false,
                // Users from before USER-1 (the owner) stay enabled.
                defaultValue: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "enabled",
                table: "accounts_user");
        }
    }
}
