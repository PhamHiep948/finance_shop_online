// Lấy Etsy client của một shop sau khi kiểm tra shop có trong database.
using Fin.Infrastructure.Finance.Interfaces;

namespace Fin.Service.Finance.Services
{
    /// <summary>Cửa vào Etsy của các handler: chỉ trả client khi shop còn tồn tại, để không gọi Etsy cho shop đã xóa.</summary>
    public sealed class EtsyShopAccess
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IEtsyClients _etsyClients;

        /// <summary>Nhận unit of work và Etsy client của các shop.</summary>
        public EtsyShopAccess(IFinanceUnitOfWork unitOfWork, IEtsyClients etsyClients)
        {
            _unitOfWork = unitOfWork;
            _etsyClients = etsyClients;
        }

        /// <summary>Etsy client của shop; shop không có trong database thì null (handler báo SHP_ERR_001).</summary>
        public async Task<IEtsyClient?> ClientAsync(long shopId, CancellationToken cancellationToken) =>
            await _unitOfWork.ShopRepository.ExistsAsync(shopId, cancellationToken) ? _etsyClients.For(shopId) : null;

        /// <summary>Shop có trong database không.</summary>
        public Task<bool> ExistsAsync(long shopId, CancellationToken cancellationToken) =>
            _unitOfWork.ShopRepository.ExistsAsync(shopId, cancellationToken);
    }
}
