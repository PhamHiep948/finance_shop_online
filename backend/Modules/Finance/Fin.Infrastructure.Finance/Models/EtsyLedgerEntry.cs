// Một dòng sao kê Etsy Payments.
namespace Fin.Infrastructure.Finance.Models
{
    /// <summary>Một dòng của tài khoản Etsy Payments; khoản bị trừ (phí, quảng cáo) có số âm.</summary>
    public sealed record EtsyLedgerEntry(
        long EntryId,
        DateOnly Created,
        string LedgerType,
        string Description,
        decimal Amount,
        string Currency);
}
