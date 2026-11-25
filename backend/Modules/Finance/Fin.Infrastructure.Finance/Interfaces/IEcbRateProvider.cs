// Giao diện lấy tỷ giá tham chiếu EUR → USD của Ngân hàng Trung ương châu Âu (ECB).
using Fin.Infrastructure.Finance.Models;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Nguồn tỷ giá ECB (qua dịch vụ Frankfurter).</summary>
    public interface IEcbRateProvider
    {
        /// <summary>Tỷ giá mới nhất; lỗi mạng thì trả tỷ giá tạm trong cấu hình.</summary>
        Task<EcbRate> GetLatestAsync(CancellationToken cancellationToken);

        /// <summary>Tỷ giá trung bình từng tháng (khóa yyyy-MM) trong khoảng ngày.</summary>
        Task<Dictionary<string, decimal>> GetMonthlyAveragesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);

        /// <summary>Tỷ giá ECB công bố từng ngày trong khoảng; cuối tuần, ngày lễ không có.</summary>
        Task<Dictionary<DateOnly, decimal>> GetDailyAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);
    }
}
