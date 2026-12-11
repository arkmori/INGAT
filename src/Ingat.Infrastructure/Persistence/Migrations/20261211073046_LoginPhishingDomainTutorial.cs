using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ingat.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LoginPhishingDomainTutorial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "login_phishing_tutorial_completed",
                table: "user_accounts",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "login_phishing_tutorial_completed",
                table: "user_accounts");
        }
    }
}
