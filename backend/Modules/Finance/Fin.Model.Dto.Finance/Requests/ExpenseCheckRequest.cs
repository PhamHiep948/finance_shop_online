// Dữ liệu đánh dấu / bỏ đánh dấu "Đã kiểm tra" của một khoản chi.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>true = đánh dấu đã kiểm tra (khóa khoản chi), false = bỏ kiểm tra để sửa được.</summary>
    public sealed class ExpenseCheckRequest
    {
        public bool Checked { get; set; }
    }
}
