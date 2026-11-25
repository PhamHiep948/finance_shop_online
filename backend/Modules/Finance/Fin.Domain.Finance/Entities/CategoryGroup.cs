// Entity nhóm danh mục dùng để lọc báo cáo.
using Fin.Domain.Shared.Common;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>Nhóm báo cáo: gom nhiều loại thu / loại chi dưới một tên để lọc báo cáo.</summary>
    public sealed class CategoryGroup : BaseEntity
    {
        public string Name { get; set; } = string.Empty;
        public List<long> CategoryIds { get; set; } = [];
        public DateTime CreatedAt { get; set; }

        /// <summary>Gán danh sách loại thuộc nhóm: bỏ id không hợp lệ, bỏ trùng, sắp xếp tăng dần.</summary>
        public void SetCategories(IEnumerable<long> ids) => CategoryIds = ids.Where(id => id > 0).Distinct().Order().ToList();
    }
}
