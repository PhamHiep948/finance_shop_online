// Giao diện đọc / ghi key và token Etsy của từng shop (file etsy.shops.json).
using Fin.Infrastructure.Finance.Models;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Lưu key và token Etsy theo id shop trong app.</summary>
    public interface IEtsyShopSecretStore
    {
        /// <summary>Đã có file lưu chưa (chưa có thì có thể chuyển key / token kiểu cũ sang).</summary>
        bool FileExists { get; }

        /// <summary>Id các shop đang có key / token đã lưu.</summary>
        IReadOnlyList<long> ShopIds();

        /// <summary>Bản sao key / token của shop; chưa lưu gì thì null.</summary>
        EtsyShopSecrets? Get(long shopId);

        /// <summary>Sửa key / token của shop (chưa có thì bắt đầu từ bản trống) rồi ghi file.</summary>
        void Update(long shopId, Action<EtsyShopSecrets> change);

        /// <summary>Xóa key / token của shop rồi ghi file.</summary>
        void Remove(long shopId);
    }
}
