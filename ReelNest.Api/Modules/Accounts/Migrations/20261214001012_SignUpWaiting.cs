using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ReelNest.Api.Accounts.Migrations
{
    /// <inheritdoc />
    public partial class SignUpWaiting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "waiting",
                table: "accounts_user",
                type: "INTEGER",
                nullable: false,
                // Sign-ups disabled before USER-9 cannot be told from users an admin disabled: they are not waiting.
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "waiting",
                table: "accounts_user");
        }
    }
}
