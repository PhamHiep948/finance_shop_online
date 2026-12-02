// Cấu hình ánh xạ entity Shop với bảng shops trong database.
using Fin.Domain.Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fin.Infrastructure.Finance.Contexts.Configurations
{
    /// <summary>Ánh xạ Shop ↔ bảng shops.</summary>
    public sealed class ShopConfiguration : IEntityTypeConfiguration<Shop>
    {
        /// <summary>Bảng shops: tên duy nhất, màu nhãn dạng #RRGGBB.</summary>
        public void Configure(EntityTypeBuilder<Shop> builder)
        {
            builder.ToTable("shops");

            builder.Property(x => x.Id).HasColumnName("id").HasConversion<ulong>().ValueGeneratedOnAdd();
            builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            builder.Property(x => x.Color).HasColumnName("color").HasColumnType("char(7)").IsRequired();

            builder.HasIndex(x => x.Name).IsUnique().HasDatabaseName("uq_shop_name");
        }
    }
}
