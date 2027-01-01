// Quy tắc "Đã kiểm tra" của khoản chi: khoản chi phải đủ những mục nào thì mới được đánh dấu đã kiểm tra.
using Fin.Domain.Finance.Constants;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Danh sách mục bắt buộc trước khi đánh dấu một khoản chi là "Đã kiểm tra": nội dung, loại chi, số tiền &gt; 0, bên nhận,
    /// phạm vi nguồn, ID hóa đơn và ít nhất một file hóa đơn (chứng từ đính kèm). Mục nào còn thiếu thì hiện nhãn cảnh báo
    /// trên danh sách (ví dụ "Chưa có hóa đơn") và không cho đánh dấu kiểm tra.
    /// </summary>
    public static class ExpenseCheck
    {
        public const string Description = "description";
        public const string Category = "category";
        public const string Amount = "amount";
        public const string Payee = "payee";
        public const string OriginScope = "originScope";
        public const string InvoiceId = "invoiceId";
        public const string InvoiceFile = "invoiceFile";

        /// <summary>Tên hiện cho người dùng của từng mục, theo đúng thứ tự kiểm tra.</summary>
        public static readonly IReadOnlyList<(string Code, string Label)> Items =
        [
            (Description, "Nội dung"),
            (Category, "Loại chi"),
            (Amount, "Số tiền"),
            (Payee, "Bên nhận"),
            (OriginScope, "Phạm vi nguồn"),
            (InvoiceId, "ID hóa đơn"),
            (InvoiceFile, "File hóa đơn"),
        ];

        /// <summary>
        /// Các mục còn thiếu của khoản chi (mã mục, theo thứ tự trong <see cref="Items"/>); khoản thu luôn trả về danh sách
        /// rỗng vì chỉ khoản chi mới có bước kiểm tra. `attachmentCount` là số chứng từ đang đính kèm.
        /// </summary>
        public static List<string> Missing(LedgerEntry entry, int attachmentCount)
        {
            if (entry.Kind != LedgerKinds.Expense)
            {
                return [];
            }

            var done = new (string Code, bool Ok)[]
            {
                (Description, !string.IsNullOrWhiteSpace(entry.Description)),
                (Category, entry.CategoryId is not null),
                (Amount, entry.Amount > 0),
                (Payee, !string.IsNullOrWhiteSpace(entry.Payee)),
                (OriginScope, !string.IsNullOrWhiteSpace(entry.OriginScope)),
                (InvoiceId, !string.IsNullOrWhiteSpace(entry.Details.InvoiceId)),
                (InvoiceFile, attachmentCount > 0),
            };
            return done.Where(x => !x.Ok).Select(x => x.Code).ToList();
        }

        /// <summary>Tên các mục còn thiếu, nối bằng dấu phẩy (dùng trong câu báo lỗi).</summary>
        public static string Labels(IEnumerable<string> codes) =>
            string.Join(", ", Items.Where(i => codes.Contains(i.Code)).Select(i => i.Label));
    }
}
