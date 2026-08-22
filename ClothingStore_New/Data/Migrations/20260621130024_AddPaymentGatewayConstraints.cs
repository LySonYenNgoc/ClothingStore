using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClothingStore.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentGatewayConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_ProcessedWebhook_EventId",
                table: "PROCESSED_WEBHOOKS");

            migrationBuilder.AlterColumn<string>(
                name: "Provider",
                table: "PROCESSED_WEBHOOKS",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "UX_ProcessedWebhook_Provider_EventId",
                table: "PROCESSED_WEBHOOKS",
                columns: new[] { "Provider", "EventId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_ProcessedWebhook_Provider_EventId",
                table: "PROCESSED_WEBHOOKS");

            migrationBuilder.AlterColumn<string>(
                name: "Provider",
                table: "PROCESSED_WEBHOOKS",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "UX_ProcessedWebhook_EventId",
                table: "PROCESSED_WEBHOOKS",
                column: "EventId",
                unique: true);
        }
    }
}
