// Cấu hình ánh xạ entity OrderStatus với bảng order_statuses trong database.
using Fin.Domain.Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fin.Infrastructure.Finance.Contexts.Configurations
{
    /// <summary>Ánh xạ OrderStatus ↔ bảng order_statuses.</summary>
    public sealed class OrderStatusConfiguration : IEntityTypeConfiguration<OrderStatus>
    {
        /// <summary>Bảng order_statuses: tên duy nhất, màu dạng #RRGGBB, cờ mặc định.</summary>
        public void Configure(EntityTypeBuilder<OrderStatus> builder)
        {
            builder.ToTable("order_statuses");

            builder.Property(x => x.Id).HasColumnName("id").HasConversion<ulong>().ValueGeneratedOnAdd();
            builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();
            builder.Property(x => x.Color).HasColumnName("color").HasColumnType("char(7)").IsRequired();
            builder.Property(x => x.IsDefault).HasColumnName("is_default").HasDefaultValue(false);

            builder.HasIndex(x => x.Name).IsUnique().HasDatabaseName("uq_status_name");
        }
    }
}
