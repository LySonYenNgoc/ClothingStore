using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClothingStore.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProductionReadinessFixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "PayloadHash",
                table: "WebhookDeadLetters",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Signature",
                table: "WEBHOOKAUDITS",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TrackingCode",
                table: "SHIPMENTS",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "SHIPMENTS",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderReferenceId",
                table: "SHIPMENTS",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_WebhookDeadLetters_CreatedAt",
                table: "WebhookDeadLetters",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookDeadLetters_IsPermanentFailure",
                table: "WebhookDeadLetters",
                column: "IsPermanentFailure");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookDeadLetters_IsResolved",
                table: "WebhookDeadLetters",
                column: "IsResolved");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookDeadLetters_PayloadHash",
                table: "WebhookDeadLetters",
                column: "PayloadHash");

            migrationBuilder.CreateIndex(
                name: "IX_WebhookDeadLetters_RetryCount",
                table: "WebhookDeadLetters",
                column: "RetryCount");

            migrationBuilder.CreateIndex(
                name: "IX_WEBHOOKAUDITS_CreatedAt",
                table: "WEBHOOKAUDITS",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_WEBHOOKAUDITS_Signature",
                table: "WEBHOOKAUDITS",
                column: "Signature");

            migrationBuilder.CreateIndex(
                name: "IX_SystemAlerts_CreatedAt",
                table: "SystemAlerts",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SystemAlerts_IsRead",
                table: "SystemAlerts",
                column: "IsRead");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTS_ProviderReferenceId",
                table: "SHIPMENTS",
                column: "ProviderReferenceId");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTS_Status",
                table: "SHIPMENTS",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTS_TrackingCode",
                table: "SHIPMENTS",
                column: "TrackingCode");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTS_UpdatedAt",
                table: "SHIPMENTS",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTEVENTS_CreatedAt",
                table: "SHIPMENTEVENTS",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTEVENTS_ShipmentId",
                table: "SHIPMENTEVENTS",
                column: "ShipmentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_WebhookDeadLetters_CreatedAt",
                table: "WebhookDeadLetters");

            migrationBuilder.DropIndex(
                name: "IX_WebhookDeadLetters_IsPermanentFailure",
                table: "WebhookDeadLetters");

            migrationBuilder.DropIndex(
                name: "IX_WebhookDeadLetters_IsResolved",
                table: "WebhookDeadLetters");

            migrationBuilder.DropIndex(
                name: "IX_WebhookDeadLetters_PayloadHash",
                table: "WebhookDeadLetters");

            migrationBuilder.DropIndex(
                name: "IX_WebhookDeadLetters_RetryCount",
                table: "WebhookDeadLetters");

            migrationBuilder.DropIndex(
                name: "IX_WEBHOOKAUDITS_CreatedAt",
                table: "WEBHOOKAUDITS");

            migrationBuilder.DropIndex(
                name: "IX_WEBHOOKAUDITS_Signature",
                table: "WEBHOOKAUDITS");

            migrationBuilder.DropIndex(
                name: "IX_SystemAlerts_CreatedAt",
                table: "SystemAlerts");

            migrationBuilder.DropIndex(
                name: "IX_SystemAlerts_IsRead",
                table: "SystemAlerts");

            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTS_ProviderReferenceId",
                table: "SHIPMENTS");

            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTS_Status",
                table: "SHIPMENTS");

            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTS_TrackingCode",
                table: "SHIPMENTS");

            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTS_UpdatedAt",
                table: "SHIPMENTS");

            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTEVENTS_CreatedAt",
                table: "SHIPMENTEVENTS");

            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTEVENTS_ShipmentId",
                table: "SHIPMENTEVENTS");

            migrationBuilder.AlterColumn<string>(
                name: "PayloadHash",
                table: "WebhookDeadLetters",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "Signature",
                table: "WEBHOOKAUDITS",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TrackingCode",
                table: "SHIPMENTS",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "SHIPMENTS",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AlterColumn<string>(
                name: "ProviderReferenceId",
                table: "SHIPMENTS",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);
        }
    }
}
