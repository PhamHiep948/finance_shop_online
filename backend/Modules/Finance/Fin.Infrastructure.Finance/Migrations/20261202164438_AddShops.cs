// Migration EF (tự sinh): tạo bảng shops (nhiều shop Etsy) và cột shop_id của ledger_entries, etsy_listing_daily.
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fin.Infrastructure.Finance.Migrations
{
    /// <inheritdoc />
    public partial class AddShops : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<ulong>(
                name: "shop_id",
                table: "ledger_entries",
                type: "bigint unsigned",
                nullable: true);

            migrationBuilder.AddColumn<ulong>(
                name: "shop_id",
                table: "etsy_listing_daily",
                type: "bigint unsigned",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "shops",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    name = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    color = table.Column<string>(type: "char(7)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_shops", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_entries_shop_id",
                table: "ledger_entries",
                column: "shop_id");

            migrationBuilder.CreateIndex(
                name: "idx_etsy_listing_daily_shop_date",
                table: "etsy_listing_daily",
                columns: new[] { "shop_id", "date" });

            migrationBuilder.CreateIndex(
                name: "uq_shop_name",
                table: "shops",
                column: "name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_ledger_shop",
                table: "ledger_entries",
                column: "shop_id",
                principalTable: "shops",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_ledger_shop",
                table: "ledger_entries");

            migrationBuilder.DropTable(
                name: "shops");

            migrationBuilder.DropIndex(
                name: "IX_ledger_entries_shop_id",
                table: "ledger_entries");

            migrationBuilder.DropIndex(
                name: "idx_etsy_listing_daily_shop_date",
                table: "etsy_listing_daily");

            migrationBuilder.DropColumn(
                name: "shop_id",
                table: "ledger_entries");

            migrationBuilder.DropColumn(
                name: "shop_id",
                table: "etsy_listing_daily");
        }
    }
}
