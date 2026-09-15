using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.Practice.APIs.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseTransfer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TransferOrders",
                columns: table => new
                {
                    TransferId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TransferDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FromWarehouseId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ToWarehouseId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RequestedByEmployeeId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ReceivedByEmployeeId = table.Column<string>(type: "nvarchar(450)", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DepartedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferOrders", x => x.TransferId);
                    table.ForeignKey(
                        name: "FK_TransferOrders_Employees_ReceivedByEmployeeId",
                        column: x => x.ReceivedByEmployeeId,
                        principalTable: "Employees",
                        principalColumn: "EmployeeId");
                    table.ForeignKey(
                        name: "FK_TransferOrders_Employees_RequestedByEmployeeId",
                        column: x => x.RequestedByEmployeeId,
                        principalTable: "Employees",
                        principalColumn: "EmployeeId");
                    table.ForeignKey(
                        name: "FK_TransferOrders_Warehouses_FromWarehouseId",
                        column: x => x.FromWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "WarehouseId");
                    table.ForeignKey(
                        name: "FK_TransferOrders_Warehouses_ToWarehouseId",
                        column: x => x.ToWarehouseId,
                        principalTable: "Warehouses",
                        principalColumn: "WarehouseId");
                });

            migrationBuilder.CreateTable(
                name: "TransferEntries",
                columns: table => new
                {
                    TransferEntryId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TransferId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MaterialId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    MaterialName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TotalQuantity = table.Column<double>(type: "float", nullable: false),
                    Id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferEntries", x => x.TransferEntryId);
                    table.ForeignKey(
                        name: "FK_TransferEntries_TransferOrders_TransferId",
                        column: x => x.TransferId,
                        principalTable: "TransferOrders",
                        principalColumn: "TransferId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TransferSubLots",
                columns: table => new
                {
                    TransferSubLotId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TransferEntryId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    MaterialSubLotId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LotNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Quantity = table.Column<double>(type: "float", nullable: false),
                    FromLocationId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ToLocationId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ToMaterialSubLotId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TransferSubLots", x => x.TransferSubLotId);
                    table.ForeignKey(
                        name: "FK_TransferSubLots_TransferEntries_TransferEntryId",
                        column: x => x.TransferEntryId,
                        principalTable: "TransferEntries",
                        principalColumn: "TransferEntryId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TransferEntries_TransferId",
                table: "TransferEntries",
                column: "TransferId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferOrders_FromWarehouseId",
                table: "TransferOrders",
                column: "FromWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferOrders_ReceivedByEmployeeId",
                table: "TransferOrders",
                column: "ReceivedByEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferOrders_RequestedByEmployeeId",
                table: "TransferOrders",
                column: "RequestedByEmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferOrders_ToWarehouseId",
                table: "TransferOrders",
                column: "ToWarehouseId");

            migrationBuilder.CreateIndex(
                name: "IX_TransferSubLots_TransferEntryId",
                table: "TransferSubLots",
                column: "TransferEntryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TransferSubLots");

            migrationBuilder.DropTable(
                name: "TransferEntries");

            migrationBuilder.DropTable(
                name: "TransferOrders");
        }
    }
}
