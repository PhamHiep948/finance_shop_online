// Unit of work giả chỉ giữ bảng dịch trong bộ nhớ, cho test chức năng dịch.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Model.Dto.Finance.Requests;

namespace Fin.Tests.Unit.Support
{
    /// <summary>
    /// Chỉ có bảng dịch trong bộ nhớ; các repository khác handler dịch không dùng nên ném NotSupportedException.
    /// </summary>
    public sealed class InMemoryTranslationUnitOfWork : IFinanceUnitOfWork, ITranslationRepository, IAuditLogRepository
    {
        private readonly List<Translation> _pending = [];
        private readonly List<Translation> _removed = [];

        public List<Translation> Rows { get; } = [];

        public int Commits { get; private set; }

        /// <summary>Các dòng lịch sử đã ghi.</summary>
        public List<AuditLog> AuditLogs { get; } = [];

        /// <summary>Repository dịch là chính đối tượng này.</summary>
        public ITranslationRepository TranslationRepository => this;

        public ICategoryRepository CategoryRepository => throw new NotSupportedException();

        public ILedgerEntryRepository LedgerEntryRepository => throw new NotSupportedException();

        public IAttachmentRepository AttachmentRepository => throw new NotSupportedException();

        public IEtsyListingStatRepository EtsyListingStatRepository => throw new NotSupportedException();
        public IOrderStatusRepository OrderStatusRepository => throw new NotSupportedException();
        public IShopRepository ShopRepository => throw new NotSupportedException();

        /// <summary>Lịch sử ghi vào danh sách AuditLogs.</summary>
        public IAuditLogRepository AuditLogRepository => this;

        public IFxMonthlyRateRepository FxMonthlyRateRepository => throw new NotSupportedException();
        public IFxDailyRateRepository FxDailyRateRepository => throw new NotSupportedException();

        public ICategoryGroupRepository CategoryGroupRepository => throw new NotSupportedException();

        /// <summary>Thêm sẵn một dòng từ điển.</summary>
        public void Seed(string source, string? de = null, bool ignored = false) =>
            Rows.Add(new Translation { SourceHash = Translation.HashOf(source), Source = source, De = de, Ignored = ignored });

        /// <summary>
        /// Mọi dòng theo thứ tự chữ gốc. Trả về bản sao, giống đọc không theo dõi của EF: sửa bản sao không ảnh hưởng dữ liệu đã lưu.
        /// </summary>
        public Task<List<Translation>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult(Rows.OrderBy(x => x.Source, StringComparer.Ordinal)
                .Select(x => new Translation { SourceHash = x.SourceHash, Source = x.Source, De = x.De, Ignored = x.Ignored, Pages = x.Pages })
                .ToList());

        /// <summary>Các dòng có mã SHA-256 trong danh sách.</summary>
        public Task<List<Translation>> GetByHashesAsync(IReadOnlyCollection<string> hashes, CancellationToken cancellationToken) =>
            Task.FromResult(Rows.Where(x => hashes.Contains(x.SourceHash)).ToList());

        /// <summary>Chờ thêm dòng khi lưu.</summary>
        public void Add(Translation translation) => _pending.Add(translation);

        /// <summary>Chờ xóa dòng khi lưu.</summary>
        public void Remove(Translation translation) => _removed.Add(translation);

        /// <summary>Thêm một dòng lịch sử.</summary>
        void IAuditLogRepository.Add(AuditLog log) => AuditLogs.Add(log);

        /// <summary>Handler dịch không tìm lịch sử.</summary>
        public Task<(List<AuditLog> Items, long Total)> SearchAsync(AuditLogSearchRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        /// <summary>Lưu giả: báo lỗi nếu trùng khóa chính (như database), thêm / xóa các dòng đang chờ, đếm số lần lưu.</summary>
        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            if (_pending.Concat(Rows).GroupBy(x => x.SourceHash).Any(g => g.Count() > 1))
            {
                throw new InvalidOperationException("Duplicate primary key.");
            }
            Rows.AddRange(_pending);
            Rows.RemoveAll(_removed.Contains);
            _pending.Clear();
            _removed.Clear();
            Commits++;
            return Task.CompletedTask;
        }

        /// <summary>Không có transaction thật: chạy thẳng `action`.</summary>
        public Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default) => action();
    }
}
