// Giao diện unit of work của module tài chính: gom mọi repository dùng chung một DbContext.
using Fin.UnitOfWork;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Truy cập mọi repository của module tài chính; lưu / transaction dùng chung.</summary>
    public interface IFinanceUnitOfWork : IUnitOfWork
    {
        ICategoryRepository CategoryRepository { get; }

        ILedgerEntryRepository LedgerEntryRepository { get; }

        IAttachmentRepository AttachmentRepository { get; }

        IAuditLogRepository AuditLogRepository { get; }

        IFxMonthlyRateRepository FxMonthlyRateRepository { get; }

        IFxDailyRateRepository FxDailyRateRepository { get; }

        ICategoryGroupRepository CategoryGroupRepository { get; }

        ITranslationRepository TranslationRepository { get; }

        IEtsyListingStatRepository EtsyListingStatRepository { get; }

        IOrderStatusRepository OrderStatusRepository { get; }

        IShopRepository ShopRepository { get; }
    }
}
