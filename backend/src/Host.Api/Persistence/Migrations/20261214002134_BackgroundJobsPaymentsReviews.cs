using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fashire.Host.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackgroundJobsPaymentsReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DurationDays",
                table: "transactions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProviderCancelReason",
                table: "transactions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProviderCancelTime",
                table: "transactions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProviderCreateTime",
                table: "transactions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProviderPerformTime",
                table: "transactions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProviderPrepareId",
                table: "transactions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProviderState",
                table: "transactions",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AiStatus",
                table: "portfolio_items",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Done");

            migrationBuilder.AddColumn<decimal>(
                name: "Rating",
                table: "designer_profiles",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "RatingCount",
                table: "designer_profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PreviewStatus",
                table: "contracts",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "None");

            // Contracts that already have a watermarked preview (created before previews moved to a background job).
            migrationBuilder.Sql("UPDATE contracts SET \"PreviewStatus\" = 'Ready' WHERE \"WatermarkedPreviewUrl\" IS NOT NULL;");

            migrationBuilder.CreateTable(
                name: "reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContractId = table.Column<Guid>(type: "uuid", nullable: false),
                    DesignerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClientId = table.Column<Guid>(type: "uuid", nullable: false),
                    Rating = table.Column<int>(type: "integer", nullable: false),
                    Comment = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reviews", x => x.Id);
                    table.CheckConstraint("CK_reviews_rating", "\"Rating\" BETWEEN 1 AND 5");
                });

            migrationBuilder.CreateIndex(
                name: "IX_transactions_Provider_ProviderCreateTime",
                table: "transactions",
                columns: new[] { "Provider", "ProviderCreateTime" });

            migrationBuilder.CreateIndex(
                name: "IX_reviews_ContractId",
                table: "reviews",
                column: "ContractId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_reviews_DesignerId",
                table: "reviews",
                column: "DesignerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reviews");

            migrationBuilder.DropIndex(
                name: "IX_transactions_Provider_ProviderCreateTime",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "DurationDays",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ProviderCancelReason",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ProviderCancelTime",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ProviderCreateTime",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ProviderPerformTime",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ProviderPrepareId",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "ProviderState",
                table: "transactions");

            migrationBuilder.DropColumn(
                name: "AiStatus",
                table: "portfolio_items");

            migrationBuilder.DropColumn(
                name: "Rating",
                table: "designer_profiles");

            migrationBuilder.DropColumn(
                name: "RatingCount",
                table: "designer_profiles");

            migrationBuilder.DropColumn(
                name: "PreviewStatus",
                table: "contracts");
        }
    }
}
