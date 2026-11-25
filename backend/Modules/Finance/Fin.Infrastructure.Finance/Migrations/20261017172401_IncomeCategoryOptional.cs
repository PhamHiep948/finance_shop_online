// Migration EF: cho phép khoản thu để trống nhóm sản phẩm (category_id được NULL).
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Fin.Infrastructure.Finance.Migrations
{
    /// <inheritdoc />
    public partial class IncomeCategoryOptional : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<ulong>(
                name: "category_id",
                table: "ledger_entries",
                type: "bigint unsigned",
                nullable: true,
                oldClrType: typeof(ulong),
                oldType: "bigint unsigned");
        }

        /// <summary>
        /// Quay lại bắt buộc có danh mục: khoản thu còn trống nhóm sản phẩm được gán về loại thu đầu tiên, vì khóa ngoại
        /// NOT NULL yêu cầu, rồi đổi cột về NOT NULL.
        /// </summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE ledger_entries SET category_id = (SELECT MIN(id) FROM categories WHERE kind = 'INCOME') " +
                "WHERE category_id IS NULL");

            migrationBuilder.AlterColumn<ulong>(
                name: "category_id",
                table: "ledger_entries",
                type: "bigint unsigned",
                nullable: false,
                defaultValue: 0ul,
                oldClrType: typeof(ulong),
                oldType: "bigint unsigned",
                oldNullable: true);
        }
    }
}
