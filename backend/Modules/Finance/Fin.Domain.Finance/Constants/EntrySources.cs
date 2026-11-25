// Nguồn tạo ra một khoản thu / chi.
namespace Fin.Domain.Finance.Constants
{
    /// <summary>
    /// Nguồn của khoản: ETSY = nhập từ Etsy, LINKED = khoản chi tiền xưởng / ship tự tạo từ khoản thu.
    /// Không có nguồn (null) = người dùng nhập tay.
    /// </summary>
    public static class EntrySources
    {
        public const string Etsy = "ETSY";
        public const string LinkedCost = "LINKED";
    }
}
