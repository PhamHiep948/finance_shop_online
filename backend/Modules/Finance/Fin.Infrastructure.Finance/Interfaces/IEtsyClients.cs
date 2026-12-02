// Giao diện lấy Etsy client của từng shop và xử lý lượt đăng nhập Etsy gọi về.
namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Mỗi shop trong app có một Etsy client riêng (key, token, dữ liệu giữ tạm riêng).</summary>
    public interface IEtsyClients
    {
        /// <summary>Etsy client của shop (tạo lần đầu, các lần sau dùng lại).</summary>
        IEtsyClient For(long shopId);

        /// <summary>Id các shop đã điền key và đã kết nối Etsy.</summary>
        IReadOnlyList<long> ReadyShopIds();

        /// <summary>Hoàn tất đăng nhập Etsy: tìm shop theo state rồi đổi code lấy token; trả về id shop.</summary>
        Task<long> CompleteAuthorizationAsync(string code, string state, CancellationToken cancellationToken);

        /// <summary>Quên shop: xóa key, token và dữ liệu giữ tạm (khi xóa shop).</summary>
        void Forget(long shopId);

        /// <summary>Xóa dữ liệu giữ tạm của mọi shop (nút "Làm mới").</summary>
        void InvalidateAll();
    }
}
