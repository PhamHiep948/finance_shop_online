// Unit of work giả giữ dữ liệu trong bộ nhớ cho test.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Mappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Tests.Unit.Support
{
    /// <summary>
    /// Unit of work giả cho test: giữ khoản thu / chi, danh mục, tỷ giá, lịch sử… trong bộ nhớ.
    /// Chỉ cài các hàm mà test Etsy, tỷ giá và tiền xưởng / ship dùng; hàm khác ném NotSupportedException.
    /// </summary>
    public sealed class InMemoryFinanceUnitOfWork : IFinanceUnitOfWork,
        ILedgerEntryRepository, ICategoryRepository, IFxMonthlyRateRepository, IFxDailyRateRepository, IAuditLogRepository,
        IEtsyListingStatRepository, IOrderStatusRepository, IShopRepository
    {
        /// <summary>Id của shop có sẵn trong mọi unit of work giả (đơn / phí quảng cáo Etsy trong test thuộc shop này).</summary>
        public const long DefaultShopId = 900;

        private readonly List<LedgerEntry> _pendingEntries = [];
        private readonly List<FxMonthlyRate> _pendingMonthly = [];
        private readonly List<FxMonthlyRate> _removedMonthly = [];
        private readonly List<FxDailyRate> _pendingDaily = [];
        private readonly List<FxDailyRate> _removedDaily = [];
        private readonly List<EtsyListingDailyStat> _pendingListingStats = [];
        private long _nextId = 1;

        public List<LedgerEntry> Entries { get; } = [];
        public List<Category> Categories { get; } = [];
        public List<FxMonthlyRate> MonthlyRates { get; } = [];
        public List<FxDailyRate> DailyRates { get; } = [];
        public List<AuditLog> AuditLogs { get; } = [];
        public List<EtsyListingDailyStat> ListingStats { get; } = [];
        public List<OrderStatus> Statuses { get; } = [];
        public List<Shop> Shops { get; } = [new Shop { Id = DefaultShopId, Name = "Shop test" }];
        public int Commits { get; private set; }

        /// <summary>Các repository đều là chính đối tượng này.</summary>
        public ILedgerEntryRepository LedgerEntryRepository => this;
        public ICategoryRepository CategoryRepository => this;
        public IFxMonthlyRateRepository FxMonthlyRateRepository => this;
        public IFxDailyRateRepository FxDailyRateRepository => this;
        public IAuditLogRepository AuditLogRepository => this;
        public IEtsyListingStatRepository EtsyListingStatRepository => this;
        public IOrderStatusRepository OrderStatusRepository => this;
        public IShopRepository ShopRepository => this;
        public IAttachmentRepository AttachmentRepository => throw new NotSupportedException();
        public ICategoryGroupRepository CategoryGroupRepository => throw new NotSupportedException();
        public ITranslationRepository TranslationRepository => throw new NotSupportedException();

        /// <summary>Thêm sẵn một danh mục.</summary>
        public InMemoryFinanceUnitOfWork WithCategory(string kind, string name)
        {
            Categories.Add(new Category { Id = _nextId++, Kind = kind, Name = name });
            return this;
        }

        /// <summary>Thêm sẵn một trạng thái đơn.</summary>
        public InMemoryFinanceUnitOfWork WithStatus(string name, bool isDefault = false)
        {
            Statuses.Add(new OrderStatus { Id = _nextId++, Name = name, IsDefault = isDefault });
            return this;
        }

        /// <summary>Thêm sẵn một shop; trả về id của shop.</summary>
        public long WithShop(string name)
        {
            var shop = new Shop { Id = _nextId++, Name = name };
            Shops.Add(shop);
            return shop.Id;
        }

        /// <summary>Thêm sẵn tỷ giá của một tháng.</summary>
        public InMemoryFinanceUnitOfWork WithMonthlyRate(string month, decimal eurToUsd)
        {
            MonthlyRates.Add(new FxMonthlyRate { Month = month, EurToUsd = eurToUsd });
            return this;
        }

        /// <summary>Thêm sẵn tỷ giá của một ngày.</summary>
        public InMemoryFinanceUnitOfWork WithDailyRate(DateOnly date, decimal eurToUsd)
        {
            DailyRates.Add(new FxDailyRate { Date = date, EurToUsd = eurToUsd });
            return this;
        }

        /// <summary>Thêm sẵn số lượt xem / yêu thích của một sản phẩm trong một ngày (mặc định thuộc shop có sẵn).</summary>
        public InMemoryFinanceUnitOfWork WithListingStat(long listingId, DateOnly date, int views, int favorites = 0, long shopId = DefaultShopId)
        {
            ListingStats.Add(new EtsyListingDailyStat { ListingId = listingId, ShopId = shopId, Date = date, Views = views, Favorites = favorites });
            return this;
        }

        /// <summary>Thêm sẵn một khoản (cấp id ngay).</summary>
        public InMemoryFinanceUnitOfWork WithEntry(LedgerEntry entry)
        {
            entry.Id = _nextId++;
            Entries.Add(entry);
            return this;
        }

        /// <summary>Lưu giả: cấp id cho khoản mới, đưa mọi thay đổi đang chờ vào dữ liệu, đếm số lần lưu.</summary>
        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            foreach (var entry in _pendingEntries)
            {
                entry.Id = _nextId++;
            }
            Entries.AddRange(_pendingEntries);
            MonthlyRates.AddRange(_pendingMonthly);
            MonthlyRates.RemoveAll(_removedMonthly.Contains);
            DailyRates.AddRange(_pendingDaily);
            DailyRates.RemoveAll(_removedDaily.Contains);
            _pendingEntries.Clear();
            _pendingMonthly.Clear();
            _removedMonthly.Clear();
            _pendingDaily.Clear();
            ListingStats.AddRange(_pendingListingStats);
            _pendingListingStats.Clear();
            _removedDaily.Clear();
            Commits++;
            return Task.CompletedTask;
        }

        /// <summary>Không có transaction thật: chạy thẳng `action`.</summary>
        public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default) => action();

        // ---- Ledger entries
        /// <summary>Mã đơn đã có khoản (của kênh bán và loại khoản này).</summary>
        public Task<HashSet<string>> GetExistingOrderCodesAsync(string salesChannel, IReadOnlyCollection<string> orderCodes, CancellationToken cancellationToken, string kind = "INCOME") =>
            Task.FromResult(Entries
                .Where(x => x.Kind == kind && x.SalesChannel == salesChannel && x.OrderCode != null && orderCodes.Contains(x.OrderCode))
                .Select(x => x.OrderCode!)
                .ToHashSet());

        /// <summary>Các khoản của loại và kênh bán có mã đơn trong danh sách.</summary>
        public Task<List<LedgerEntry>> GetByOrderCodesAsync(string kind, string salesChannel, IReadOnlyCollection<string> orderCodes, CancellationToken cancellationToken) =>
            Task.FromResult(Entries
                .Where(x => x.Kind == kind && x.SalesChannel == salesChannel && x.OrderCode != null && orderCodes.Contains(x.OrderCode))
                .ToList());

        /// <summary>Chờ thêm khoản khi lưu.</summary>
        void ILedgerEntryRepository.Add(LedgerEntry entry) => _pendingEntries.Add(entry);

        Task<(List<LedgerEntryResponse> Items, long Total)> ILedgerEntryRepository.SearchAsync(string kind, LedgerSearchRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        /// <summary>Một khoản chưa xóa, dạng trả về.</summary>
        Task<LedgerEntryResponse?> ILedgerEntryRepository.GetResponseAsync(string kind, long id, CancellationToken cancellationToken) =>
            Task.FromResult(Entries.FirstOrDefault(x => x.Kind == kind && x.Id == id && x.DeletedAt == null) is { } entry
                ? LedgerEntryMapper.ToResponse(entry, entry.Attachments.Count)
                : null);
        Task<LedgerEntryResponse?> ILedgerEntryRepository.GetAnyResponseAsync(long id, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<List<LedgerEntryResponse>> ILedgerEntryRepository.GetDeletedResponsesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        /// <summary>Một khoản chưa xóa.</summary>
        Task<LedgerEntry?> ILedgerEntryRepository.GetAsync(string kind, long id, CancellationToken cancellationToken) =>
            Task.FromResult(Entries.FirstOrDefault(x => x.Kind == kind && x.Id == id && x.DeletedAt == null));
        Task<LedgerEntry?> ILedgerEntryRepository.GetAnyAsync(long id, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<List<LedgerEntry>> ILedgerEntryRepository.GetDeletedAsync(DateTime? deletedBefore, CancellationToken cancellationToken) => throw new NotSupportedException();
        /// <summary>Các khoản chi gắn với khoản thu (deleted = lấy khoản đã xóa).</summary>
        Task<List<LedgerEntry>> ILedgerEntryRepository.GetLinkedExpensesAsync(long incomeId, bool deleted, CancellationToken cancellationToken) =>
            Task.FromResult(Entries
                .Where(x => x.Kind == "EXPENSE" && x.LinkedIncomeId == incomeId && (x.DeletedAt != null) == deleted)
                .ToList());
        void ILedgerEntryRepository.Remove(LedgerEntry entry) => throw new NotSupportedException();

        // ---- Categories
        /// <summary>Id danh mục theo loại và tên.</summary>
        public Task<long?> FindIdByNameAsync(string kind, string name, CancellationToken cancellationToken) =>
            Task.FromResult(Categories.Where(x => x.Kind == kind && x.Name == name).Select(x => (long?)x.Id).FirstOrDefault());

        Task<List<CategoryResponse>> ICategoryRepository.GetListAsync(string kind, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<Category?> ICategoryRepository.GetByIdAsync(long id, string kind, CancellationToken cancellationToken) => throw new NotSupportedException();
        /// <summary>Có danh mục id này thuộc loại `kind` không.</summary>
        Task<bool> ICategoryRepository.ExistsAsync(long id, string kind, CancellationToken cancellationToken) =>
            Task.FromResult(Categories.Any(x => x.Id == id && x.Kind == kind));
        Task<bool> ICategoryRepository.NameExistsAsync(string kind, string name, long? excludeId, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<int> ICategoryRepository.CountEntriesAsync(long id, string kind, bool deleted, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<int> ICategoryRepository.ClearScopeAsync(long scopeId, CancellationToken cancellationToken) => throw new NotSupportedException();
        Task<int> ICategoryRepository.CountCheckedScopeAsync(long scopeId, CancellationToken cancellationToken) => throw new NotSupportedException();
        /// <summary>Thêm danh mục ngay (cấp id luôn).</summary>
        void ICategoryRepository.Add(Category category)
        {
            category.Id = _nextId++;
            Categories.Add(category);
        }
        void ICategoryRepository.Remove(Category category) => throw new NotSupportedException();

        // ---- Monthly rates
        /// <summary>Mọi tỷ giá tháng.</summary>
        Task<Dictionary<string, decimal>> IFxMonthlyRateRepository.GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult(MonthlyRates.ToDictionary(x => x.Month, x => x.EurToUsd));

        /// <summary>Tỷ giá của một tháng.</summary>
        Task<FxMonthlyRate?> IFxMonthlyRateRepository.GetAsync(string month, CancellationToken cancellationToken) =>
            Task.FromResult(MonthlyRates.FirstOrDefault(x => x.Month == month));

        /// <summary>Chờ thêm tỷ giá tháng khi lưu.</summary>
        void IFxMonthlyRateRepository.Add(FxMonthlyRate rate) => _pendingMonthly.Add(rate);
        /// <summary>Chờ xóa tỷ giá tháng khi lưu.</summary>
        void IFxMonthlyRateRepository.Remove(FxMonthlyRate rate) => _removedMonthly.Add(rate);

        // ---- Daily rates
        /// <summary>Mọi tỷ giá ngày.</summary>
        Task<Dictionary<DateOnly, decimal>> IFxDailyRateRepository.GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult(DailyRates.ToDictionary(x => x.Date, x => x.EurToUsd));

        /// <summary>Tỷ giá của một ngày.</summary>
        Task<FxDailyRate?> IFxDailyRateRepository.GetAsync(DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult(DailyRates.FirstOrDefault(x => x.Date == date));

        /// <summary>Chờ thêm tỷ giá ngày khi lưu.</summary>
        void IFxDailyRateRepository.Add(FxDailyRate rate) => _pendingDaily.Add(rate);
        /// <summary>Chờ xóa tỷ giá ngày khi lưu.</summary>
        void IFxDailyRateRepository.Remove(FxDailyRate rate) => _removedDaily.Add(rate);

        // ---- Etsy listing counts per day
        /// <summary>Ngày đầu tiên có số lượt xem.</summary>
        Task<DateOnly?> IEtsyListingStatRepository.GetFirstDateAsync(long shopId, CancellationToken cancellationToken) =>
            Task.FromResult(ListingStats.Where(x => x.ShopId == shopId).Select(x => (DateOnly?)x.Date).Min());

        /// <summary>Với mỗi sản phẩm của shop, dòng gần nhất có ngày ≤ `onOrBefore`.</summary>
        Task<List<EtsyListingDailyStat>> IEtsyListingStatRepository.GetLatestAsync(long shopId, DateOnly onOrBefore, CancellationToken cancellationToken) =>
            Task.FromResult(ListingStats
                .Where(x => x.ShopId == shopId && x.Date <= onOrBefore)
                .GroupBy(x => x.ListingId)
                .Select(g => g.MaxBy(x => x.Date)!)
                .ToList());

        /// <summary>Các dòng của đúng một ngày.</summary>
        Task<List<EtsyListingDailyStat>> IEtsyListingStatRepository.GetByDateAsync(DateOnly date, CancellationToken cancellationToken) =>
            Task.FromResult(ListingStats.Where(x => x.Date == date).ToList());

        /// <summary>Chờ thêm dòng lượt xem khi lưu.</summary>
        void IEtsyListingStatRepository.Add(EtsyListingDailyStat stat) => _pendingListingStats.Add(stat);

        // ---- Order statuses
        Task<List<OrderStatusResponse>> IOrderStatusRepository.GetListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        /// <summary>Mọi trạng thái.</summary>
        Task<List<OrderStatus>> IOrderStatusRepository.GetAllAsync(CancellationToken cancellationToken) => Task.FromResult(Statuses.ToList());
        /// <summary>Một trạng thái theo id.</summary>
        Task<OrderStatus?> IOrderStatusRepository.GetByIdAsync(long id, CancellationToken cancellationToken) =>
            Task.FromResult(Statuses.FirstOrDefault(x => x.Id == id));
        /// <summary>Có trạng thái id này không.</summary>
        Task<bool> IOrderStatusRepository.ExistsAsync(long id, CancellationToken cancellationToken) => Task.FromResult(Statuses.Any(x => x.Id == id));
        /// <summary>Có trạng thái khác trùng tên không.</summary>
        Task<bool> IOrderStatusRepository.NameExistsAsync(string name, long? excludeId, CancellationToken cancellationToken) =>
            Task.FromResult(Statuses.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase) && x.Id != excludeId));
        /// <summary>Id trạng thái mặc định (không có cờ thì trạng thái đầu tiên).</summary>
        Task<long?> IOrderStatusRepository.GetDefaultIdAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Statuses.OrderByDescending(x => x.IsDefault).ThenBy(x => x.Id).Select(x => (long?)x.Id).FirstOrDefault());
        /// <summary>Chuyển các khoản từ trạng thái này sang trạng thái khác ngay.</summary>
        Task<int> IOrderStatusRepository.MoveEntriesAsync(long fromId, long toId, CancellationToken cancellationToken)
        {
            var moved = Entries.Where(x => x.StatusId == fromId).ToList();
            moved.ForEach(x => x.StatusId = toId);
            return Task.FromResult(moved.Count);
        }
        /// <summary>Thêm trạng thái ngay (cấp id luôn).</summary>
        void IOrderStatusRepository.Add(OrderStatus status)
        {
            status.Id = _nextId++;
            Statuses.Add(status);
        }
        /// <summary>Xóa trạng thái ngay.</summary>
        void IOrderStatusRepository.Remove(OrderStatus status) => Statuses.Remove(status);

        // ---- Shops
        /// <summary>Mọi shop theo id.</summary>
        Task<List<Shop>> IShopRepository.GetAllAsync(CancellationToken cancellationToken) => Task.FromResult(Shops.OrderBy(x => x.Id).ToList());
        /// <summary>Số khoản chưa xóa theo shop.</summary>
        Task<Dictionary<long, long>> IShopRepository.CountEntriesAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Entries.Where(x => !x.IsDeleted && x.ShopId != null).GroupBy(x => x.ShopId!.Value).ToDictionary(g => g.Key, g => g.LongCount()));
        /// <summary>Shop có khoản nào không (kể cả đã xóa).</summary>
        Task<bool> IShopRepository.HasEntriesAsync(long shopId, CancellationToken cancellationToken) => Task.FromResult(Entries.Any(x => x.ShopId == shopId));
        /// <summary>Một shop theo id.</summary>
        Task<Shop?> IShopRepository.GetByIdAsync(long id, CancellationToken cancellationToken) => Task.FromResult(Shops.FirstOrDefault(x => x.Id == id));
        /// <summary>Có shop id này không.</summary>
        Task<bool> IShopRepository.ExistsAsync(long id, CancellationToken cancellationToken) => Task.FromResult(Shops.Any(x => x.Id == id));
        /// <summary>Có shop khác trùng tên không.</summary>
        Task<bool> IShopRepository.NameExistsAsync(string name, long? excludeId, CancellationToken cancellationToken) =>
            Task.FromResult(Shops.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase) && x.Id != excludeId));
        /// <summary>Thêm shop ngay (cấp id luôn).</summary>
        void IShopRepository.Add(Shop shop)
        {
            shop.Id = _nextId++;
            Shops.Add(shop);
        }
        /// <summary>Xóa shop ngay.</summary>
        void IShopRepository.Remove(Shop shop) => Shops.Remove(shop);

        // ---- Audit log
        /// <summary>Thêm dòng lịch sử ngay.</summary>
        void IAuditLogRepository.Add(AuditLog log) => AuditLogs.Add(log);

        Task<(List<AuditLog> Items, long Total)> IAuditLogRepository.SearchAsync(AuditLogSearchRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
