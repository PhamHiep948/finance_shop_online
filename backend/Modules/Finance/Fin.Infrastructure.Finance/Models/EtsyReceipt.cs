// Một đơn Etsy (receipt) đọc từ API.
namespace Fin.Infrastructure.Finance.Models
{
    /// <summary>
    /// Đơn Etsy: mã, ngày, loại tiền, các dòng sản phẩm, tổng giá, giảm giá, thành tiền, ship, thuế, nước người mua,
    /// số tiền đã hoàn.
    /// </summary>
    public sealed record EtsyReceipt(
        string ReceiptId,
        DateOnly Created,
        string Currency,
        IReadOnlyList<EtsyReceiptItem> Items,
        decimal TotalPrice,
        decimal Discount,
        decimal Subtotal,
        decimal Shipping,
        decimal Tax,
        string Country,
        decimal Refunded);
}
