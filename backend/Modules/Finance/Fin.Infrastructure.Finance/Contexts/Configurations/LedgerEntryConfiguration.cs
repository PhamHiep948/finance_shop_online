// Cấu hình ánh xạ entity LedgerEntry với bảng ledger_entries trong database.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts.Converters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fin.Infrastructure.Finance.Contexts.Configurations
{
    /// <summary>Ánh xạ LedgerEntry ↔ bảng ledger_entries.</summary>
    public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
    {
        /// <summary>
        /// Bảng ledger_entries: tên cột, độ chính xác số tiền, cột details kiểu JSON (đổi qua LedgerDetailsConverter), các
        /// thuộc tính tính toán không lưu, chỉ mục theo (loại, ngày) và theo khoản thu gắn kèm, khóa ngoại tới danh mục
        /// (không cho xóa danh mục đang dùng) và tới trạng thái đơn (xóa trạng thái thì phải chuyển các đơn sang trạng thái
        /// khác trước).
        /// </summary>
        public void Configure(EntityTypeBuilder<LedgerEntry> builder)
        {
            builder.ToTable("ledger_entries");

            builder.Property(x => x.Id).HasColumnName("id").HasConversion<ulong>().ValueGeneratedOnAdd();
            builder.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(10).IsRequired();
            builder.Property(x => x.Date).HasColumnName("date").HasColumnType("date");
            builder.Property(x => x.Description).HasColumnName("description").HasMaxLength(500).IsRequired();
            builder.Property(x => x.CategoryId).HasColumnName("category_id").HasConversion<ulong?>();
            builder.Property(x => x.Amount).HasColumnName("amount").HasPrecision(18, 2);
            builder.Property(x => x.TaxPercent).HasColumnName("tax_percent").HasPrecision(6, 2);
            builder.Property(x => x.AmountAfterTax).HasColumnName("amount_after_tax").HasPrecision(18, 2);
            builder.Property(x => x.CurrencyCode).HasColumnName("currency_code").HasColumnType("char(3)").HasDefaultValue("USD").IsRequired();
            builder.Property(x => x.OrderCode).HasColumnName("order_code").HasMaxLength(150);
            builder.Property(x => x.SaleRegion).HasColumnName("sale_region").HasMaxLength(30);
            builder.Property(x => x.SalesChannel).HasColumnName("sales_channel").HasMaxLength(40);
            builder.Property(x => x.ProductQty).HasColumnName("product_qty");
            builder.Property(x => x.Payee).HasColumnName("payee").HasMaxLength(255);
            builder.Property(x => x.OriginScope).HasColumnName("origin_scope").HasMaxLength(30);
            builder.Property(x => x.PaymentMethod).HasColumnName("payment_method").HasMaxLength(40);
            builder.Property(x => x.Source).HasColumnName("source").HasMaxLength(20);
            builder.Property(x => x.LinkedIncomeId).HasColumnName("linked_income_id").HasConversion<ulong?>();
            builder.Property(x => x.StatusId).HasColumnName("status_id").HasConversion<ulong?>();
            builder.Property(x => x.ShopId).HasColumnName("shop_id").HasConversion<ulong?>();
            builder.Property(x => x.Details)
                .HasColumnName("details")
                .HasColumnType("json")
                .HasConversion(LedgerDetailsConverter.Converter, LedgerDetailsConverter.Comparer);
            builder.Property(x => x.CreatedAt)
                .HasColumnName("created_at")
                .HasColumnType("datetime")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAdd();
            builder.Property(x => x.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("datetime")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAddOrUpdate();
            builder.Property(x => x.DeletedAt).HasColumnName("deleted_at").HasColumnType("datetime");
            builder.Property(x => x.CheckedAt).HasColumnName("checked_at").HasColumnType("datetime");

            builder.Ignore(x => x.IsDeleted);
            builder.Ignore(x => x.IsFromEtsy);
            builder.Ignore(x => x.IsEtsyAds);

            builder.HasIndex(x => new { x.Kind, x.Date }).HasDatabaseName("idx_kind_date");
            builder.HasIndex(x => x.LinkedIncomeId).HasDatabaseName("idx_linked_income");

            builder.HasOne<Category>()
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .HasConstraintName("fk_ledger_category")
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<OrderStatus>()
                .WithMany()
                .HasForeignKey(x => x.StatusId)
                .HasConstraintName("fk_ledger_status")
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Shop>()
                .WithMany()
                .HasForeignKey(x => x.ShopId)
                .HasConstraintName("fk_ledger_shop")
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
