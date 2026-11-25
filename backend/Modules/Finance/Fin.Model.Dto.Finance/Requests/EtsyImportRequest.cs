// Danh sách đơn Etsy người dùng chọn để nhập thành khoản thu.
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Các đơn Etsy đã chọn (đúng dữ liệu đơn lấy từ danh sách đơn).</summary>
    public sealed class EtsyImportRequest
    {
        public List<EtsyOrderDto>? Orders { get; set; }
    }
}
