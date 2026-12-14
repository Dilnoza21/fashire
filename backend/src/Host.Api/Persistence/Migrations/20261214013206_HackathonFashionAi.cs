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
            migrationBuilder.AddColumn<long>(
                name: "PerceptualHash",
                table: "portfolio_items",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StyleProfileJson",
                table: "portfolio_items",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "DeliverableHash",
                table: "contracts",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalityWarningJson",
                table: "contracts",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PerceptualHash",
                table: "portfolio_items");

            migrationBuilder.DropColumn(
                name: "StyleProfileJson",
                table: "portfolio_items");

            migrationBuilder.DropColumn(
                name: "DeliverableHash",
                table: "contracts");

            migrationBuilder.DropColumn(
                name: "OriginalityWarningJson",
                table: "contracts");
        }
    }
}
