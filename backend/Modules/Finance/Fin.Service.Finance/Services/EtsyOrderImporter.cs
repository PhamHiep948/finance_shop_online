// Nhập đơn Etsy thành khoản thu (bỏ đơn đã có, ghi lịch sử).
using System.Globalization;
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Mappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;

namespace Fin.Service.Finance.Services
{
    /// <summary>Nhập đơn Etsy (đã đổi sang EtsyOrderDto) thành khoản thu; dùng cho nhập tay và đồng bộ tự động.</summary>
    public sealed class EtsyOrderImporter
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly AuditTrail _auditTrail;

        /// <summary>Nhận unit of work và lịch sử.</summary>
        public EtsyOrderImporter(IFinanceUnitOfWork unitOfWork, AuditTrail auditTrail)
        {
            _unitOfWork = unitOfWork;
            _auditTrail = auditTrail;
        }

        /// <summary>
        /// Đơn thuộc shop `shopId`. Luồng: bỏ đơn đã có khoản (kể cả trong thùng rác), đơn trùng và đơn thiếu dữ liệu → tạo khoản thu với trạng thái
        /// đơn mặc định người dùng đã chọn (không lấy trạng thái của Etsy) và ghi lịch sử trong một transaction. Đơn Etsy là dữ liệu gốc (chỉ đọc, không bao giờ trùng) nên được nhập cả vào kỳ đã khóa sổ:
        /// đó là cách bổ sung đơn của tháng / quý đã qua. Trả về số đơn đã nhập và số đơn bỏ qua.
        /// </summary>
        public async Task<EtsyImportResponse> ImportAsync(IReadOnlyCollection<EtsyOrderDto> orders, long shopId, string auditNote, CancellationToken cancellationToken)
        {
            if (orders.Count == 0)
            {
                return new EtsyImportResponse(0, 0);
            }

            var existing = await _unitOfWork.LedgerEntryRepository.GetExistingOrderCodesAsync(
                SalesValues.ChannelEtsy, orders.Select(o => o.ReceiptId).ToList(), cancellationToken);
            var fresh = orders
                .Where(o => !existing.Contains(o.ReceiptId) && IsUsable(o))
                .DistinctBy(o => o.ReceiptId)
                .ToList();
            if (fresh.Count == 0)
            {
                return new EtsyImportResponse(0, orders.Count);
            }

            var statusId = await _unitOfWork.OrderStatusRepository.GetDefaultIdAsync(cancellationToken);
            await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var entries = fresh.Select(o => ToEntry(o, shopId, statusId)).ToList();
                entries.ForEach(_unitOfWork.LedgerEntryRepository.Add);
                await _unitOfWork.CommitAsync(cancellationToken);
                foreach (var entry in entries)
                {
                    _auditTrail.Log(entry.Kind, entry.Id, AuditActions.Create, entry.Description, auditNote,
                        AuditTrail.Diff(null, LedgerEntryMapper.ToResponse(entry, 0)));
                }
                return true;
            }, cancellationToken);

            return new EtsyImportResponse(fresh.Count, orders.Count - fresh.Count);
        }

        /// <summary>Đơn dùng được: ngày đúng dạng, có tên, số tiền không âm.</summary>
        private static bool IsUsable(EtsyOrderDto order) =>
            DateOnly.TryParseExact(order.Date, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            && !string.IsNullOrWhiteSpace(order.Description)
            && order.Amount >= 0;

        /// <summary>
        /// Tạo khoản thu từ một đơn Etsy. Số tiền lưu đúng loại tiền của đơn (EUR lưu EUR, USD lưu USD), không quy đổi.
        /// Etsy không có nhóm sản phẩm nên để trống, người dùng tự chọn sau. Trạng thái đơn là `statusId` (trạng thái mặc định).
        /// </summary>
        private static LedgerEntry ToEntry(EtsyOrderDto order, long shopId, long? statusId)
        {
            var description = order.Description.Trim();
            var entry = new LedgerEntry
            {
                Kind = LedgerKinds.Income,
                Date = DateOnly.ParseExact(order.Date, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture),
                Description = description.Length > FinanceConstants.DescriptionMaxLength ? description[..FinanceConstants.DescriptionMaxLength] : description,
                CategoryId = null,
                CurrencyCode = SalesValues.CurrencyOf(order.Currency),
                OrderCode = order.ReceiptId,
                SaleRegion = order.SaleRegion,
                SalesChannel = SalesValues.ChannelEtsy,
                ProductQty = order.Quantity,
                PaymentMethod = SalesValues.PaymentCreditCard,
                Source = EntrySources.Etsy,
                StatusId = statusId,
                ShopId = shopId,
                Details = new LedgerDetails
                {
                    ItemTotal = order.ItemTotal,
                    DiscountAmount = order.Discount,
                    Subtotal = order.Subtotal,
                    ShippingAmount = order.Shipping,
                    TaxAmount = order.Tax,
                    ReferenceCode = $"ETSY-{order.ReceiptId}",
                    Note = string.Join(" ", new[] { $"Nhập từ Etsy ({order.Country}, {order.Currency}).", order.Note }.Where(x => !string.IsNullOrEmpty(x))),
                },
            };
            entry.SetAmounts(order.Amount, order.TaxPercent, order.AmountAfterTax);
            return entry;
        }
    }
}
