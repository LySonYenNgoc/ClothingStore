using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClothingStore.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinalPaymentConcurrencyAndPerformance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_One_Success_Transaction_Per_Order",
                table: "TRANSACTIONS");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "TRANSACTIONS",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransaction_OrderId",
                table: "TRANSACTIONS",
                column: "OrderId");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "TRANSACTIONS",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "ORDERS",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "INVENTORY_RESERVATIONS",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentTransaction_Status_CreatedAt",
                table: "TRANSACTIONS",
                columns: new[] { "Status", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PaymentTransaction_Status_CreatedAt",
                table: "TRANSACTIONS");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "TRANSACTIONS");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "ORDERS");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "INVENTORY_RESERVATIONS");

            migrationBuilder.DropIndex(
                name: "IX_PaymentTransaction_OrderId",
                table: "TRANSACTIONS");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "TRANSACTIONS",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.CreateIndex(
                name: "UX_One_Success_Transaction_Per_Order",
                table: "TRANSACTIONS",
                column: "OrderId",
                unique: true,
                filter: "[Status] = 'Success'");
        }
    }
}
