// Dữ liệu thêm / sửa nhóm báo cáo.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Tên nhóm và danh sách id loại thu / loại chi thuộc nhóm (để trống = giữ nguyên).</summary>
    public sealed class CategoryGroupRequest
    {
        public string? Name { get; set; }
        public List<long>? CategoryIds { get; set; }
    }
}
