// Unit of work của module tài chính.
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.UnitOfWork;

namespace Fin.Infrastructure.Finance.UnitOfWorks
{
    /// <summary>Gom mọi repository của module tài chính, dùng chung một FinanceContext để lưu / chạy transaction.</summary>
    public sealed class FinanceUnitOfWork : BaseUnitOfWork, IFinanceUnitOfWork
    {
        /// <summary>Nhận DbContext và các repository từ DI.</summary>
        public FinanceUnitOfWork(
            FinanceContext context,
            ICategoryRepository categoryRepository,
            ILedgerEntryRepository ledgerEntryRepository,
            IAttachmentRepository attachmentRepository,
            IAuditLogRepository auditLogRepository,
            IFxMonthlyRateRepository fxMonthlyRateRepository,
            IFxDailyRateRepository fxDailyRateRepository,
            ICategoryGroupRepository categoryGroupRepository,
            ITranslationRepository translationRepository,
            IEtsyListingStatRepository etsyListingStatRepository,
            IOrderStatusRepository orderStatusRepository,
            IShopRepository shopRepository)
            : base(context)
        {
            CategoryRepository = categoryRepository;
            LedgerEntryRepository = ledgerEntryRepository;
            AttachmentRepository = attachmentRepository;
            AuditLogRepository = auditLogRepository;
            FxMonthlyRateRepository = fxMonthlyRateRepository;
            FxDailyRateRepository = fxDailyRateRepository;
            CategoryGroupRepository = categoryGroupRepository;
            TranslationRepository = translationRepository;
            EtsyListingStatRepository = etsyListingStatRepository;
            OrderStatusRepository = orderStatusRepository;
            ShopRepository = shopRepository;
        }

        public ICategoryRepository CategoryRepository { get; }

        public ILedgerEntryRepository LedgerEntryRepository { get; }

        public IAttachmentRepository AttachmentRepository { get; }

        public IAuditLogRepository AuditLogRepository { get; }

        public IFxMonthlyRateRepository FxMonthlyRateRepository { get; }

        public IFxDailyRateRepository FxDailyRateRepository { get; }

        public ICategoryGroupRepository CategoryGroupRepository { get; }

        public ITranslationRepository TranslationRepository { get; }

        public IEtsyListingStatRepository EtsyListingStatRepository { get; }

        public IOrderStatusRepository OrderStatusRepository { get; }

        public IShopRepository ShopRepository { get; }
    }
}
