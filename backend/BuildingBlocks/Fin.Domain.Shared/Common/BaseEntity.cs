// Lớp gốc cho mọi entity lưu trong database: chỉ có khóa chính Id kiểu long.
namespace Fin.Domain.Shared.Common
{
    /// <summary>Lớp gốc của entity: mọi bảng dùng khóa chính Id (số tự tăng).</summary>
    public abstract class BaseEntity : IEntity<long>
    {
        public long Id { get; set; }
    }
}
