// Tạo danh mục, trạng thái đơn mặc định khi database còn trống, chuyển dữ liệu phạm vi kiểu cũ và gán dữ liệu Etsy cũ cho shop.
using System.Globalization;
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fin.Infrastructure.Finance.Seed
{
    /// <summary>Tạo dữ liệu mặc định: loại thu, loại chi, phạm vi khoản chi, trạng thái đơn, shop cho dữ liệu Etsy cũ.</summary>
    public sealed class FinanceSeeder
    {
        private const string LegacyDomestic = "DOMESTIC";
        private const string LegacyInternational = "INTERNATIONAL";
        private const string ScopeDomestic = "Nội địa";
        private const string ScopeInternational = "Quốc tế";
        /// <summary>Tên shop tạo cho dữ liệu Etsy ghi trước khi có nhiều shop (giống EtsyLegacyShopMigrator).</summary>
        private const string LegacyShopName = "Shop Etsy";

        private static readonly string[] IncomeCategories = ["Bán hàng", "Thu khác"];

        private static readonly string[] ExpenseCategories =
        [
            "Nguyên vật liệu", "Bao bì / đóng gói", "Vận chuyển", "Quảng cáo", "Phí dịch vụ",
            "Lương nhân viên", "Điện / nước / Internet", "Thuê mặt bằng", "Công cụ / thiết bị", "Chi khác",
        ];

        /// <summary>
        /// Trạng thái đơn mặc định (tên, màu). "Hoàn thành" là mặc định để đơn cũ và đơn mới hiện như trước khi có trạng
        /// thái tự chọn; người dùng đổi trạng thái mặc định ở trang Khoản thu.
        /// </summary>
        private static readonly (string Name, string Color, bool IsDefault)[] OrderStatuses =
        [
            ("Chờ xử lý", "#D97706", false),
            ("Đang làm", "#2563EB", false),
            ("Đã gửi hàng", "#7C3AED", false),
            ("Hoàn thành", "#16A34A", true),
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
        /// "Nội địa" thì lần chạy sau không bị tạo lại) → đổi phạm vi kiểu cũ sang id → trạng thái đơn → shop của dữ liệu
        /// Etsy cũ.
        /// </summary>
        public async Task SeedAsync(CancellationToken cancellationToken)
        {
            await SeedKindAsync(CategoryKinds.Income, IncomeCategories, cancellationToken);
            await SeedKindAsync(CategoryKinds.Expense, ExpenseCategories, cancellationToken);
            await SeedKindAsync(CategoryKinds.Scope, [ScopeDomestic, ScopeInternational], cancellationToken);
            await ConvertLegacyScopesAsync(cancellationToken);
            await SeedOrderStatusesAsync(cancellationToken);
            await AssignLegacyShopAsync(cancellationToken);
        }

        /// <summary>
        /// Dữ liệu Etsy ghi khi app chỉ có một shop chưa có shop_id. Còn dòng như vậy thì gán cho shop đầu tiên (chưa có
        /// shop nào thì tạo "Shop Etsy"): đơn và phí quảng cáo nhập từ Etsy, lượt xem sản phẩm đã ghi, và tiền xưởng / ship
        /// gắn với khoản thu (theo shop của khoản thu đó). Chạy lại không làm gì vì không còn dòng thiếu shop.
        /// </summary>
        private async Task AssignLegacyShopAsync(CancellationToken cancellationToken)
        {
            var hasEntries = await _context.LedgerEntries.AnyAsync(x => x.Source == EntrySources.Etsy && x.ShopId == null, cancellationToken);
            var hasStats = await _context.EtsyListingDailyStats.AnyAsync(x => x.ShopId == null, cancellationToken);
            if (hasEntries || hasStats)
            {
                var shopId = await _context.Shops.OrderBy(x => x.Id).Select(x => (long?)x.Id).FirstOrDefaultAsync(cancellationToken);
                if (shopId is null)
                {
                    var shop = new Shop { Name = LegacyShopName };
                    _context.Shops.Add(shop);
                    await _context.SaveChangesAsync(cancellationToken);
                    shopId = shop.Id;
                    _logger.LogInformation("Created shop {Id} for the Etsy data recorded before multi-shop", shopId);
                }

                var entries = await _context.LedgerEntries
                    .Where(x => x.Source == EntrySources.Etsy && x.ShopId == null)
                    .ExecuteUpdateAsync(u => u.SetProperty(x => x.ShopId, shopId), cancellationToken);
                var stats = await _context.EtsyListingDailyStats
                    .Where(x => x.ShopId == null)
                    .ExecuteUpdateAsync(u => u.SetProperty(x => x.ShopId, shopId), cancellationToken);
                _logger.LogInformation("Assigned {Entries} Etsy entries and {Stats} listing stats to shop {Id}", entries, stats, shopId);
            }

            var costs = await _context.LedgerEntries
                .Where(x => x.LinkedIncomeId != null && x.ShopId == null)
                .Join(_context.LedgerEntries.Where(i => i.ShopId != null), x => x.LinkedIncomeId, i => (long?)i.Id, (x, i) => new { x.Id, i.ShopId })
                .ToListAsync(cancellationToken);
            foreach (var group in costs.GroupBy(x => x.ShopId))
            {
                var ids = group.Select(x => x.Id).ToList();
                await _context.LedgerEntries
                    .Where(x => ids.Contains(x.Id))
                    .ExecuteUpdateAsync(u => u.SetProperty(x => x.ShopId, group.Key), cancellationToken);
            }
            if (costs.Count > 0)
            {
                _logger.LogInformation("Assigned {Count} linked costs to the shop of their income", costs.Count);
            }
        }

        /// <summary>
        /// Tạo các trạng thái đơn mặc định khi bảng còn trống (xóa hết thì lần sau mới tạo lại), rồi gán trạng thái mặc định
        /// cho các khoản thu chưa có trạng thái (khoản thu ghi trước khi có trạng thái đơn).
        /// </summary>
        private async Task SeedOrderStatusesAsync(CancellationToken cancellationToken)
        {
            if (!await _context.OrderStatuses.AnyAsync(cancellationToken))
            {
                foreach (var (name, color, isDefault) in OrderStatuses)
                {
                    _context.OrderStatuses.Add(new OrderStatus { Name = name, Color = color, IsDefault = isDefault });
                    await _context.SaveChangesAsync(cancellationToken);
                }
                _logger.LogInformation("Seeded {Count} default order statuses", OrderStatuses.Length);
            }

            var defaultId = await _context.OrderStatuses
                .OrderByDescending(x => x.IsDefault)
                .ThenBy(x => x.Id)
                .Select(x => (long?)x.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (defaultId is null)
            {
                return;
            }
            var filled = await _context.LedgerEntries
                .Where(x => x.Kind == LedgerKinds.Income && x.StatusId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.StatusId, defaultId), cancellationToken);
            if (filled > 0)
            {
                _logger.LogInformation("Set default order status {Id} for {Count} incomes", defaultId, filled);
            }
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
