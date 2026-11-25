// Tỷ giá ECB lấy được.
namespace Fin.Infrastructure.Finance.Models
{
    /// <summary>
    /// Tỷ giá 1 EUR = EurToUsd USD, ngày công bố, và có lấy tự động được không (false = tỷ giá tạm trong cấu hình).
    /// </summary>
    public sealed record EcbRate(decimal EurToUsd, string Date, bool Auto);
}
