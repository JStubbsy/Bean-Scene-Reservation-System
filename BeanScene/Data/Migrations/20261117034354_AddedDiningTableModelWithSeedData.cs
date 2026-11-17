using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BeanScene.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedDiningTableModelWithSeedData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DiningTables",
                columns: table => new
                {
                    TableId = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    AreaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiningTables", x => x.TableId);
                    table.ForeignKey(
                        name: "FK_DiningTables_Areas_AreaId",
                        column: x => x.AreaId,
                        principalTable: "Areas",
                        principalColumn: "AreaId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "DiningTables",
                columns: new[] { "TableId", "AreaId" },
                values: new object[,]
                {
                    { "B1", 3 },
                    { "B10", 3 },
                    { "B2", 3 },
                    { "B3", 3 },
                    { "B4", 3 },
                    { "B5", 3 },
                    { "B6", 3 },
                    { "B7", 3 },
                    { "B8", 3 },
                    { "B9", 3 },
                    { "M1", 1 },
                    { "M10", 1 },
                    { "M2", 1 },
                    { "M3", 1 },
                    { "M4", 1 },
                    { "M5", 1 },
                    { "M6", 1 },
                    { "M7", 1 },
                    { "M8", 1 },
                    { "M9", 1 },
                    { "O1", 2 },
                    { "O10", 2 },
                    { "O2", 2 },
                    { "O3", 2 },
                    { "O4", 2 },
                    { "O5", 2 },
                    { "O6", 2 },
                    { "O7", 2 },
                    { "O8", 2 },
                    { "O9", 2 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_DiningTables_AreaId",
                table: "DiningTables",
                column: "AreaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DiningTables");
        }
    }
}
