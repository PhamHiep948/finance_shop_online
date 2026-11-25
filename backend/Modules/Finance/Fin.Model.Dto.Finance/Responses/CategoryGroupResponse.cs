// Một nhóm báo cáo trả về cho frontend.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Nhóm báo cáo: id, tên, các id loại thuộc nhóm.</summary>
    public sealed class CategoryGroupResponse
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public IReadOnlyList<long> CategoryIds { get; set; } = [];
    }
}
