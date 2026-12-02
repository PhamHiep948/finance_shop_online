// Cấu hình ánh xạ entity EtsyListingDailyStat với bảng etsy_listing_daily trong database.
using Fin.Domain.Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fin.Infrastructure.Finance.Contexts.Configurations
{
    /// <summary>Ánh xạ EtsyListingDailyStat ↔ bảng etsy_listing_daily.</summary>
    public sealed class EtsyListingDailyStatConfiguration : IEntityTypeConfiguration<EtsyListingDailyStat>
    {
        /// <summary>Bảng etsy_listing_daily: khóa chính (sản phẩm, ngày), cột shop, chỉ mục theo ngày và theo (shop, ngày).</summary>
        public void Configure(EntityTypeBuilder<EtsyListingDailyStat> builder)
        {
            builder.ToTable("etsy_listing_daily");

            builder.HasKey(x => new { x.ListingId, x.Date });
            builder.Property(x => x.ListingId).HasColumnName("listing_id").ValueGeneratedNever();
            builder.Property(x => x.ShopId).HasColumnName("shop_id").HasConversion<ulong?>();
            builder.Property(x => x.Date).HasColumnName("date").HasColumnType("date");
            builder.Property(x => x.Views).HasColumnName("views");
            builder.Property(x => x.Favorites).HasColumnName("favorites");
            builder.Property(x => x.UpdatedAt)
                .HasColumnName("updated_at")
                .HasColumnType("datetime")
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .ValueGeneratedOnAddOrUpdate();

            builder.HasIndex(x => x.Date).HasDatabaseName("idx_etsy_listing_daily_date");
            builder.HasIndex(x => new { x.ShopId, x.Date }).HasDatabaseName("idx_etsy_listing_daily_shop_date");
        }
    }
}
