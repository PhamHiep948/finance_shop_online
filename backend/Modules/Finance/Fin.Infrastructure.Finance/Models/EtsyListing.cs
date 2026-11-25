// Một sản phẩm Etsy đọc từ API.
namespace Fin.Infrastructure.Finance.Models
{
    /// <summary>
    /// Sản phẩm Etsy. Views và Favorites là số tích lũy từ khi đăng: Etsy không cho số theo khoảng thời gian.
    /// </summary>
    public sealed record EtsyListing(
        long ListingId,
        string Title,
        string State,
        string Url,
        string? ImageUrl,
        int Views,
        int Favorites,
        int Quantity,
        decimal Price,
        string Currency);
}
