using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WMS.Practice.APIs.Migrations
{
    /// <inheritdoc />
    public partial class AddLotCounters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LotCounters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Prefix = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CounterDate = table.Column<DateTime>(type: "date", nullable: false),
                    LastSequence = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LotCounters", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LotCounters_Prefix_CounterDate",
                table: "LotCounters",
                columns: new[] { "Prefix", "CounterDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LotCounters");
        }
    }
}
