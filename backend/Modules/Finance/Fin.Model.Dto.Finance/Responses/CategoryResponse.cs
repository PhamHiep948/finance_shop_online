// Một danh mục trả về cho frontend.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Danh mục: id, tên, và số khoản đang dùng danh mục này (Used).</summary>
    public sealed class CategoryResponse
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public long Used { get; set; }
    }
}
