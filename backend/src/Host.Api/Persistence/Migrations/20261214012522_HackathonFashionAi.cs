using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fashire.Host.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HackathonFashionAi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StyleProfileJson",
                table: "portfolio_items",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StyleProfileJson",
                table: "portfolio_items");
        }
    }
}
