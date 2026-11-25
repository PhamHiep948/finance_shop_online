// Cập nhật cấu trúc database lên phiên bản mới nhất và tạo dữ liệu mặc định.
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fin.Migration
{
    /// <summary>
    /// Chạy migration và tạo dữ liệu mặc định; đây là nơi duy nhất thay đổi cấu trúc database (API không tự migrate khi chạy).
    /// </summary>
    public sealed class MigrationRunner
    {
        private readonly FinanceContext _context;
        private readonly LegacyDatabaseBaseline _baseline;
        private readonly FinanceSeeder _seeder;
        private readonly ILogger<MigrationRunner> _logger;

        /// <summary>Nhận DbContext, công cụ nhận diện database cũ, công cụ tạo dữ liệu mặc định và logger.</summary>
        public MigrationRunner(FinanceContext context, LegacyDatabaseBaseline baseline, FinanceSeeder seeder, ILogger<MigrationRunner> logger)
        {
            _context = context;
            _baseline = baseline;
            _seeder = seeder;
            _logger = logger;
        }

        /// <summary>
        /// Luồng: đưa database cũ (nếu có) về mốc migration đầu tiên → ghi log các migration còn chờ → chạy migration → tạo
        /// danh mục mặc định. Trả về 0 khi thành công.
        /// </summary>
        public async Task<int> RunAsync(CancellationToken cancellationToken)
        {
            await _baseline.ApplyAsync(cancellationToken);

            var pending = (await _context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            _logger.LogInformation("Pending migrations for FinanceContext: {Count} {Names}", pending.Count, string.Join(", ", pending));
            await _context.Database.MigrateAsync(cancellationToken);

            await _seeder.SeedAsync(cancellationToken);
            _logger.LogInformation("Database is up to date");
            return 0;
        }
    }
}
