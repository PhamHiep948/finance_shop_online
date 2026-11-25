// Một dòng sản phẩm trong đơn Etsy.
namespace Fin.Infrastructure.Finance.Models
{
    /// <summary>
    /// Dòng sản phẩm: tên, số lượng, id sản phẩm (0 khi Etsy không còn sản phẩm đó), đơn giá theo loại tiền của đơn.
    /// </summary>
    public sealed record EtsyReceiptItem(string Title, int Quantity, long ListingId = 0, decimal Price = 0);
}
