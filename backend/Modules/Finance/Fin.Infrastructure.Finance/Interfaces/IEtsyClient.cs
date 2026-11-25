// Giao diện gọi API Etsy: kết nối tài khoản, lấy đơn, sản phẩm, sao kê Etsy Payments.
using Fin.Infrastructure.Finance.Models;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Gọi Etsy Open API v3 của shop.</summary>
    public interface IEtsyClient
    {
        /// <summary>Đã điền key và đã kết nối tài khoản Etsy, sẵn sàng gọi API.</summary>
        bool IsReady { get; }

        /// <summary>Trạng thái key và kết nối hiện tại.</summary>
        Task<EtsyConnectionStatus> GetStatusAsync(CancellationToken cancellationToken);

        /// <summary>Tạo địa chỉ trang đăng nhập Etsy (OAuth) để người dùng cho phép app truy cập shop.</summary>
        Task<string> CreateAuthorizeUrlAsync(CancellationToken cancellationToken);

        /// <summary>Hoàn tất đăng nhập: đổi mã Etsy gửi về lấy token và lưu lại.</summary>
        Task CompleteAuthorizationAsync(string code, string state, CancellationToken cancellationToken);

        /// <summary>Ngắt kết nối: xóa token đã lưu.</summary>
        void Disconnect();

        /// <summary>Quên dữ liệu sản phẩm, đơn, sao kê đang giữ tạm để xem nhanh (nút "Làm mới").</summary>
        void InvalidateCache();

        /// <summary>Các đơn đã thanh toán trong khoảng ngày.</summary>
        Task<IReadOnlyList<EtsyReceipt>> GetPaidReceiptsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);

        /// <summary>Sản phẩm đang bán và đã hết hàng của shop.</summary>
        Task<IReadOnlyList<EtsyListing>> GetListingsAsync(CancellationToken cancellationToken);

        /// <summary>Các dòng sao kê Etsy Payments (bán hàng, phí, quảng cáo, rút tiền) phát sinh trong khoảng ngày.</summary>
        Task<IReadOnlyList<EtsyLedgerEntry>> GetLedgerEntriesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken);
    }
}
