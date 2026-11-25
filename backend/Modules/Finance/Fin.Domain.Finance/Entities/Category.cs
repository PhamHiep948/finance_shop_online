// Entity danh mục: nhóm sản phẩm (khoản thu), loại chi hoặc phạm vi khoản chi.
using Fin.Domain.Shared.Common;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>Danh mục: Kind cho biết là loại thu, loại chi hay phạm vi; Name là tên hiển thị.</summary>
    public sealed class Category : BaseEntity
    {
        public string Kind { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}
