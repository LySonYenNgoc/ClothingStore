using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClothingStore.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddShipmentCompositeIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTS_ShippingProviderId",
                table: "SHIPMENTS");

            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTS_Status",
                table: "SHIPMENTS");

            migrationBuilder.DropIndex(
                name: "IX_SHIPMENTS_UpdatedAt",
                table: "SHIPMENTS");

            migrationBuilder.CreateTable(
                name: "SystemAuditLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Action = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TargetId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AdminUsername = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AdminId = table.Column<int>(type: "int", nullable: true),
                    Details = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IpAddress = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsSuccess = table.Column<bool>(type: "bit", nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SystemAuditLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Shipment_Provider_Status_Updated",
                table: "SHIPMENTS",
                columns: new[] { "ShippingProviderId", "Status", "UpdatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SystemAuditLogs_Action",
                table: "SystemAuditLogs",
                column: "Action");

            migrationBuilder.CreateIndex(
                name: "IX_SystemAuditLogs_AdminId",
                table: "SystemAuditLogs",
                column: "AdminId");

            migrationBuilder.CreateIndex(
                name: "IX_SystemAuditLogs_CreatedAt",
                table: "SystemAuditLogs",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SystemAuditLogs_IsSuccess",
                table: "SystemAuditLogs",
                column: "IsSuccess");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SystemAuditLogs");

            migrationBuilder.DropIndex(
                name: "IX_Shipment_Provider_Status_Updated",
                table: "SHIPMENTS");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTS_ShippingProviderId",
                table: "SHIPMENTS",
                column: "ShippingProviderId");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTS_Status",
                table: "SHIPMENTS",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTS_UpdatedAt",
                table: "SHIPMENTS",
                column: "UpdatedAt");
        }
    }
}
