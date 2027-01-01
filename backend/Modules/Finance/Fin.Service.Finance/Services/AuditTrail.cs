// Ghi lịch sử chỉnh sửa và tính các trường đã đổi giữa hai phiên bản của một khoản.
using System.Globalization;
using System.Text.Json;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Service.Finance.Services
{
    /// <summary>Ghi lịch sử chỉnh sửa (thêm dòng audit log, lưu khi commit) và so sánh trước / sau.</summary>
    public sealed class AuditTrail
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        /// <summary>Các trường của khoản được theo dõi trong lịch sử, kèm cách lấy giá trị.</summary>
        private static readonly (string Field, Func<LedgerEntryResponse, object?> Value)[] TrackedFields =
        [
            ("date", x => x.Date),
            ("description", x => x.Description),
            ("categoryId", x => x.CategoryId),
            ("statusId", x => x.StatusId),
            ("shopId", x => x.ShopId),
            ("amount", x => x.Amount),
            ("taxPercent", x => x.TaxPercent),
            ("amountAfterTax", x => x.AmountAfterTax),
            ("currencyCode", x => x.CurrencyCode),
            ("orderCode", x => x.OrderCode),
            ("saleRegion", x => x.SaleRegion),
            ("salesChannel", x => x.SalesChannel),
            ("productQty", x => x.ProductQty),
            ("payee", x => x.Payee),
            ("originScope", x => x.OriginScope),
            ("paymentMethod", x => x.PaymentMethod),
            ("referenceCode", x => x.ReferenceCode),
            ("unitPrice", x => x.UnitPrice),
            ("itemTotal", x => x.ItemTotal),
            ("discountAmount", x => x.DiscountAmount),
            ("discountCode", x => x.DiscountCode),
            ("subtotal", x => x.Subtotal),
            ("shippingAmount", x => x.ShippingAmount),
            ("taxAmount", x => x.TaxAmount),
            ("note", x => x.Note),
            ("invoiceId", x => x.InvoiceId),
            ("checked", x => x.CheckedAt is null ? null : "Đã kiểm tra"),
        ];

        /// <summary>Các trường là số tiền.</summary>
        private static readonly HashSet<string> MoneyFields =
            ["amount", "amountAfterTax", "unitPrice", "itemTotal", "discountAmount", "subtotal", "shippingAmount", "taxAmount"];

        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận unit of work để thêm dòng lịch sử.</summary>
        public AuditTrail(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Thêm một dòng lịch sử: đối tượng, thao tác, tên (cắt bớt nếu quá dài), ghi chú, các trường đã đổi dạng JSON.
        /// </summary>
        public void Log(string entityType, long entityId, string action, string label, string? detail = null,
            IReadOnlyDictionary<string, AuditChange>? changes = null)
        {
            _unitOfWork.AuditLogRepository.Add(new AuditLog
            {
                EntityType = entityType,
                EntityId = entityId,
                Action = action,
                Label = label.Length > AuditLog.LabelMaxLength ? label[..AuditLog.LabelMaxLength] : label,
                Detail = detail,
                Changes = changes is { Count: > 0 } ? JsonSerializer.Serialize(changes, JsonOptions) : null,
            });
        }

        /// <summary>
        /// So sánh hai phiên bản của khoản (before = null khi thêm mới, after = null khi xóa), trả về các trường đã đổi.
        /// Số tiền lưu theo loại tiền đã chọn, nên khi có số tiền đổi thì luôn kèm loại tiền (kể cả loại tiền không đổi),
        /// để trang Lịch sử hiện đúng € / $.
        /// </summary>
        public static Dictionary<string, AuditChange> Diff(LedgerEntryResponse? before, LedgerEntryResponse? after)
        {
            var changes = new Dictionary<string, AuditChange>();
            foreach (var (field, value) in TrackedFields)
            {
                var from = Normalize(before is null ? null : value(before));
                var to = Normalize(after is null ? null : value(after));
                if (from != to)
                {
                    changes[field] = new AuditChange(from, to);
                }
            }
            if (after is not null && Normalize(after.CurrencyCode) is { } currency
                && !changes.ContainsKey("currencyCode") && changes.Keys.Any(MoneyFields.Contains))
            {
                changes["currencyCode"] = new AuditChange(currency, currency);
            }
            return changes;
        }

        /// <summary>Thay đổi tên (dùng cho lịch sử danh mục).</summary>
        public static Dictionary<string, AuditChange> NameChange(string? from, string to) => new() { ["name"] = new AuditChange(from, to) };

        /// <summary>
        /// Đổi giá trị thành chữ để so sánh: "29.00" và 29 là cùng một số, chuỗi rỗng coi như không có giá trị.
        /// </summary>
        private static string? Normalize(object? value)
        {
            var text = value switch
            {
                null => null,
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString(),
            };
            text = text?.Trim();
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number)
                ? number.ToString("0.##########", CultureInfo.InvariantCulture)
                : text;
        }
    }
}
