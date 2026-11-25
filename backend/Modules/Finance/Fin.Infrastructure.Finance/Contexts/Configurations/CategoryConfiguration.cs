// Cấu hình ánh xạ entity Category với bảng categories trong database.
using Fin.Domain.Finance.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Fin.Infrastructure.Finance.Contexts.Configurations
{
    /// <summary>Ánh xạ Category ↔ bảng categories.</summary>
    public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        /// <summary>
        /// Bảng categories: id kiểu BIGINT UNSIGNED trong schema cũ (entity dùng long cho đơn giản), tên duy nhất trong
        /// từng loại.
        /// </summary>
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("categories");

            builder.Property(x => x.Id).HasColumnName("id").HasConversion<ulong>().ValueGeneratedOnAdd();
            builder.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(10).IsRequired();
            builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(150).IsRequired();

            builder.HasIndex(x => new { x.Kind, x.Name }).IsUnique().HasDatabaseName("uq_kind_name");
        }
    }
}
