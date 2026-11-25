// Kết quả cập nhật phí quảng cáo Etsy vào Khoản chi.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Số tháng có phí quảng cáo được thêm thành khoản chi mới (Created) và số tháng có khoản chi được cập nhật theo số
    /// Etsy mới (Updated).
    /// </summary>
    public sealed class EtsyAdsSyncResponse
    {
        /// <summary>Tạo kết quả với số tháng thêm mới và số tháng cập nhật.</summary>
        public EtsyAdsSyncResponse(int created, int updated)
        {
            Created = created;
            Updated = updated;
        }

        public int Created { get; }
        public int Updated { get; }
    }
}
