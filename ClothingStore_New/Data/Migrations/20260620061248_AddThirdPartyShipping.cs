using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClothingStore.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddThirdPartyShipping : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WeightInGrams",
                table: "PRODUCTVARIANTS",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryType",
                table: "ORDERS",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ShipmentId",
                table: "ORDERS",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WeightInGramsSnapshot",
                table: "ORDERDETAILS",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "SHIPPINGPROVIDERS",
                columns: table => new
                {
                    ShippingProviderId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProviderCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProviderName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SHIPPINGPROVIDERS", x => x.ShippingProviderId);
                });

            migrationBuilder.CreateTable(
                name: "WEBHOOKAUDITS",
                columns: table => new
                {
                    AuditId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProviderCode = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Signature = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsSuccess = table.Column<bool>(type: "bit", nullable: false),
                    ErrorMessage = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WEBHOOKAUDITS", x => x.AuditId);
                });

            migrationBuilder.CreateTable(
                name: "SHIPMENTS",
                columns: table => new
                {
                    ShipmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    ShippingProviderId = table.Column<int>(type: "int", nullable: false),
                    TrackingCode = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProviderReferenceId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ShippingFee = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SHIPMENTS", x => x.ShipmentId);
                    table.ForeignKey(
                        name: "FK_SHIPMENTS_SHIPPINGPROVIDERS_ShippingProviderId",
                        column: x => x.ShippingProviderId,
                        principalTable: "SHIPPINGPROVIDERS",
                        principalColumn: "ShippingProviderId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SHIPMENTEVENTS",
                columns: table => new
                {
                    ShipmentEventId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShipmentId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderStatus = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SHIPMENTEVENTS", x => x.ShipmentEventId);
                    table.ForeignKey(
                        name: "FK_SHIPMENTEVENTS_SHIPMENTS_ShipmentId",
                        column: x => x.ShipmentId,
                        principalTable: "SHIPMENTS",
                        principalColumn: "ShipmentId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ORDERS_ShipmentId",
                table: "ORDERS",
                column: "ShipmentId",
                unique: true,
                filter: "[ShipmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UQ_ShipmentEvent_Status",
                table: "SHIPMENTEVENTS",
                columns: new[] { "ShipmentId", "Status" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SHIPMENTS_ShippingProviderId",
                table: "SHIPMENTS",
                column: "ShippingProviderId");

            migrationBuilder.AddForeignKey(
                name: "FK_ORDERS_SHIPMENTS_ShipmentId",
                table: "ORDERS",
                column: "ShipmentId",
                principalTable: "SHIPMENTS",
                principalColumn: "ShipmentId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ORDERS_SHIPMENTS_ShipmentId",
                table: "ORDERS");

            migrationBuilder.DropTable(
                name: "SHIPMENTEVENTS");

            migrationBuilder.DropTable(
                name: "WEBHOOKAUDITS");

            migrationBuilder.DropTable(
                name: "SHIPMENTS");

            migrationBuilder.DropTable(
                name: "SHIPPINGPROVIDERS");

            migrationBuilder.DropIndex(
                name: "IX_ORDERS_ShipmentId",
                table: "ORDERS");

            migrationBuilder.DropColumn(
                name: "WeightInGrams",
                table: "PRODUCTVARIANTS");

            migrationBuilder.DropColumn(
                name: "DeliveryType",
                table: "ORDERS");

            migrationBuilder.DropColumn(
                name: "ShipmentId",
                table: "ORDERS");

            migrationBuilder.DropColumn(
                name: "WeightInGramsSnapshot",
                table: "ORDERDETAILS");
        }
    }
}
