// Một trạng thái đơn trả về cho frontend.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Trạng thái đơn: id, tên, màu, có phải mặc định không, và số khoản thu đang ở trạng thái này (Used).</summary>
    public sealed class OrderStatusResponse
    {
        public long Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public long Used { get; set; }
    }
}
