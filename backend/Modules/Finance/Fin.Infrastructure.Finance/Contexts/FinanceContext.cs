// DbContext của module tài chính: các bảng của database và cách ánh xạ.
using Fin.Domain.Finance.Entities;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Contexts
{
    /// <summary>DbContext EF Core: mỗi DbSet là một bảng; cấu hình bảng lấy từ các lớp *Configuration.</summary>
    public sealed class FinanceContext : DbContext
    {
        /// <summary>Nhận cấu hình kết nối database.</summary>
        public FinanceContext(DbContextOptions<FinanceContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories => Set<Category>();
        public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
        public DbSet<Attachment> Attachments => Set<Attachment>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<FxMonthlyRate> FxMonthlyRates => Set<FxMonthlyRate>();
        public DbSet<FxDailyRate> FxDailyRates => Set<FxDailyRate>();
        public DbSet<CategoryGroup> CategoryGroups => Set<CategoryGroup>();
        public DbSet<Translation> Translations => Set<Translation>();
        public DbSet<EtsyListingDailyStat> EtsyListingDailyStats => Set<EtsyListingDailyStat>();
        public DbSet<OrderStatus> OrderStatuses => Set<OrderStatus>();
        public DbSet<Shop> Shops => Set<Shop>();

        /// <summary>Nạp mọi cấu hình bảng (IEntityTypeConfiguration) trong assembly này.</summary>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(FinanceContext).Assembly);
            base.OnModelCreating(modelBuilder);
        }
    }
}
