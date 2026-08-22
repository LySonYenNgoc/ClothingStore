using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClothingStore.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryReservationEngine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS TR_ProductVariants_UpdatedAt");

            // migrationBuilder.DropForeignKey(
            //     name: "FK_TRANSACTIONS_ORDERS_OrderID",
            //     table: "TRANSACTIONS");

            migrationBuilder.RenameColumn(
                name: "OrderID",
                table: "TRANSACTIONS",
                newName: "OrderId");

            migrationBuilder.RenameColumn(
                name: "TransactionDate",
                table: "TRANSACTIONS",
                newName: "CreatedAt");

            migrationBuilder.RenameColumn(
                name: "PaymentGateway",
                table: "TRANSACTIONS",
                newName: "RawResponse");

            migrationBuilder.RenameColumn(
                name: "ExternalID",
                table: "TRANSACTIONS",
                newName: "ProviderTransactionId");

            migrationBuilder.RenameColumn(
                name: "TransactionID",
                table: "TRANSACTIONS",
                newName: "Id");

            // migrationBuilder.RenameIndex(
            //     name: "IX_TRANSACTIONS_ExternalID",
            //     table: "TRANSACTIONS",
            //     newName: "UX_PaymentTransaction_ProviderTxId");

            migrationBuilder.Sql(@"
                DECLARE @ConstraintName nvarchar(200)
                -- Drop default constraint
                SELECT @ConstraintName = d.name 
                FROM sys.default_constraints d 
                INNER JOIN sys.columns c ON d.parent_object_id = c.object_id AND d.parent_column_id = c.column_id
                WHERE d.parent_object_id = OBJECT_ID('PRODUCTVARIANTS') AND c.name = 'StockQuantity'
                IF @ConstraintName IS NOT NULL
                   EXEC('ALTER TABLE PRODUCTVARIANTS DROP CONSTRAINT ' + @ConstraintName)

                -- Drop check constraint
                SET @ConstraintName = NULL
                SELECT @ConstraintName = name 
                FROM sys.check_constraints 
                WHERE parent_object_id = OBJECT_ID('PRODUCTVARIANTS') AND name LIKE 'CK__PRODUCTVA__Stock%'
                IF @ConstraintName IS NOT NULL
                   EXEC('ALTER TABLE PRODUCTVARIANTS DROP CONSTRAINT ' + @ConstraintName)

                -- Drop SP if Schema bound
                IF OBJECT_ID('sp_GetEffectivePrice', 'P') IS NOT NULL
                   EXEC('DROP PROCEDURE sp_GetEffectivePrice')
            ");

            migrationBuilder.RenameColumn(
                name: "StockQuantity",
                table: "PRODUCTVARIANTS",
                newName: "ReservedStock");

            migrationBuilder.AddColumn<string>(
                name: "Currency",
                table: "TRANSACTIONS",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "TRANSACTIONS",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                table: "TRANSACTIONS",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "TRANSACTIONS",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PhysicalStock",
                table: "PRODUCTVARIANTS",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "PRODUCTVARIANTS",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "INVENTORY_RESERVATIONS",
                columns: table => new
                {
                    ReservationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    VariantId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    ExpiredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INVENTORY_RESERVATIONS", x => x.ReservationId);
                    table.ForeignKey(
                        name: "FK_INVENTORY_RESERVATIONS_ORDERS_OrderId",
                        column: x => x.OrderId,
                        principalTable: "ORDERS",
                        principalColumn: "OrderID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_INVENTORY_RESERVATIONS_PRODUCTVARIANTS_VariantId",
                        column: x => x.VariantId,
                        principalTable: "PRODUCTVARIANTS",
                        principalColumn: "VariantID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PROCESSED_WEBHOOKS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PROCESSED_WEBHOOKS", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_INVENTORY_RESERVATIONS_VariantId",
                table: "INVENTORY_RESERVATIONS",
                column: "VariantId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservation_Order_Variant",
                table: "INVENTORY_RESERVATIONS",
                columns: new[] { "OrderId", "VariantId" });

            migrationBuilder.CreateIndex(
                name: "UX_ProcessedWebhook_EventId",
                table: "PROCESSED_WEBHOOKS",
                column: "EventId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TRANSACTIONS_ORDERS_OrderId",
                table: "TRANSACTIONS",
                column: "OrderId",
                principalTable: "ORDERS",
                principalColumn: "OrderID",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TRANSACTIONS_ORDERS_OrderId",
                table: "TRANSACTIONS");

            migrationBuilder.DropTable(
                name: "INVENTORY_RESERVATIONS");

            migrationBuilder.DropTable(
                name: "PROCESSED_WEBHOOKS");

            migrationBuilder.DropColumn(
                name: "Currency",
                table: "TRANSACTIONS");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "TRANSACTIONS");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "TRANSACTIONS");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "TRANSACTIONS");

            migrationBuilder.DropColumn(
                name: "PhysicalStock",
                table: "PRODUCTVARIANTS");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "PRODUCTVARIANTS");

            migrationBuilder.RenameColumn(
                name: "OrderId",
                table: "TRANSACTIONS",
                newName: "OrderID");

            migrationBuilder.RenameColumn(
                name: "RawResponse",
                table: "TRANSACTIONS",
                newName: "PaymentGateway");

            migrationBuilder.RenameColumn(
                name: "ProviderTransactionId",
                table: "TRANSACTIONS",
                newName: "ExternalID");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "TRANSACTIONS",
                newName: "TransactionDate");

            migrationBuilder.RenameColumn(
                name: "Id",
                table: "TRANSACTIONS",
                newName: "TransactionID");

            // migrationBuilder.RenameIndex(
            //     name: "UX_PaymentTransaction_ProviderTxId",
            //     table: "TRANSACTIONS",
            //     newName: "IX_TRANSACTIONS_ExternalID");

            migrationBuilder.RenameColumn(
                name: "ReservedStock",
                table: "PRODUCTVARIANTS",
                newName: "StockQuantity");

            // migrationBuilder.AddForeignKey(
            //     name: "FK_TRANSACTIONS_ORDERS_OrderID",
            //     table: "TRANSACTIONS",
            //     column: "OrderID",
            //     principalTable: "ORDERS",
            //     principalColumn: "OrderID",
            //     onDelete: ReferentialAction.Cascade);
        }
    }
}
