// Dữ liệu thêm / đổi tên danh mục.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Tên danh mục (nhóm sản phẩm, loại chi hoặc phạm vi).</summary>
    public sealed class CategoryRequest
    {
        public string? Name { get; set; }
    }
}
