// Tạo danh mục mặc định khi database còn trống và chuyển dữ liệu phạm vi kiểu cũ.
using System.Globalization;
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fin.Infrastructure.Finance.Seed
{
    /// <summary>Tạo dữ liệu mặc định: loại thu, loại chi, phạm vi khoản chi.</summary>
    public sealed class FinanceSeeder
    {
        private const string LegacyDomestic = "DOMESTIC";
        private const string LegacyInternational = "INTERNATIONAL";
        private const string ScopeDomestic = "Nội địa";
        private const string ScopeInternational = "Quốc tế";

        private static readonly string[] IncomeCategories = ["Bán hàng", "Thu khác"];

        private static readonly string[] ExpenseCategories =
        [
            "Nguyên vật liệu", "Bao bì / đóng gói", "Vận chuyển", "Quảng cáo", "Phí dịch vụ",
            "Lương nhân viên", "Điện / nước / Internet", "Thuê mặt bằng", "Công cụ / thiết bị", "Chi khác",
        ];

        private readonly FinanceContext _context;
        private readonly ILogger<FinanceSeeder> _logger;

        /// <summary>Nhận DbContext và logger.</summary>
        public FinanceSeeder(FinanceContext context, ILogger<FinanceSeeder> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Luồng: tạo loại thu → loại chi → phạm vi (mỗi loại chỉ tạo khi loại đó chưa có dòng nào, nên người dùng xóa
        /// "Nội địa" thì lần chạy sau không bị tạo lại) → đổi phạm vi kiểu cũ sang id.
        /// </summary>
        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            await SeedKindAsync(CategoryKinds.Income, IncomeCategories, cancellationToken);
            await SeedKindAsync(CategoryKinds.Expense, ExpenseCategories, cancellationToken);
            await SeedKindAsync(CategoryKinds.Scope, [ScopeDomestic, ScopeInternational], cancellationToken);
            await ConvertLegacyScopesAsync(cancellationToken);
        }

        /// <summary>
        /// Thêm các tên mặc định của một loại nếu loại đó đang trống. Lưu từng dòng một để id tự tăng đúng thứ tự khai báo.
        /// </summary>
        private async Task SeedKindAsync(string kind, IReadOnlyList<string> names, CancellationToken cancellationToken)
        {
            if (await _context.Categories.AnyAsync(x => x.Kind == kind, cancellationToken))
            {
                return;
            }

            foreach (var name in names)
            {
                _context.Categories.Add(new Category { Kind = kind, Name = name });
                await _context.SaveChangesAsync(cancellationToken);
            }
            _logger.LogInformation("Seeded {Count} default categories of kind {Kind}", names.Count, kind);
        }

        /// <summary>
        /// Dữ liệu cũ lưu phạm vi là DOMESTIC / INTERNATIONAL; nay phạm vi là danh mục sửa được, khoản chi lưu id của nó.
        /// Đổi các khoản dùng mã cũ sang id của phạm vi "Nội địa" / "Quốc tế" (nếu hai phạm vi này còn).
        /// </summary>
        private async Task ConvertLegacyScopesAsync(CancellationToken cancellationToken)
        {
            foreach (var (legacyCode, scopeName) in new[] { (LegacyDomestic, ScopeDomestic), (LegacyInternational, ScopeInternational) })
            {
                var scopeId = await _context.Categories
                    .Where(x => x.Kind == CategoryKinds.Scope && x.Name == scopeName)
                    .Select(x => (long?)x.Id)
                    .FirstOrDefaultAsync(cancellationToken);
                if (scopeId is null)
                {
                    continue;
                }

                var value = scopeId.Value.ToString(CultureInfo.InvariantCulture);
                var converted = await _context.LedgerEntries
                    .Where(x => x.OriginScope == legacyCode)
                    .ExecuteUpdateAsync(s => s.SetProperty(x => x.OriginScope, value), cancellationToken);
                if (converted > 0)
                {
                    _logger.LogInformation("Converted {Count} entries from scope code {Code} to scope id {Id}", converted, legacyCode, value);
                }
            }
        }
    }
}
