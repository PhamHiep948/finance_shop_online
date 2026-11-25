// Hai loại khoản trong sổ: khoản thu và khoản chi.
namespace Fin.Domain.Finance.Constants
{
    /// <summary>Loại khoản: INCOME (khoản thu) hoặc EXPENSE (khoản chi).</summary>
    public static class LedgerKinds
    {
        public const string Income = "INCOME";
        public const string Expense = "EXPENSE";
    }
}
