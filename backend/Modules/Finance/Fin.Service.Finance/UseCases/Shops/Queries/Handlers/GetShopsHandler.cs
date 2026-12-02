// Handler xử lý: lấy danh sách shop.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Shops.Queries.Handlers
{
    /// <summary>Handler MediatR: lấy danh sách shop.</summary>
    public sealed class GetShopsHandler : IRequestHandler<GetShopsQuery, Response<List<ShopResponse>>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IEtsyShopSecretStore _secrets;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetShopsHandler(IFinanceUnitOfWork unitOfWork, IEtsyShopSecretStore secrets)
        {
            _unitOfWork = unitOfWork;
            _secrets = secrets;
        }

        /// <summary>
        /// Mọi shop theo thứ tự tạo, kèm số khoản chưa xóa và tình trạng key / kết nối đọc từ file key (không gọi Etsy, để
        /// tải nhanh; kiểm tra key thật bằng /etsy/status).
        /// </summary>
        public async Task<Response<List<ShopResponse>>> Handle(GetShopsQuery request, CancellationToken cancellationToken)
        {
            var shops = await _unitOfWork.ShopRepository.GetAllAsync(cancellationToken);
            var usage = await _unitOfWork.ShopRepository.CountEntriesAsync(cancellationToken);
            return Response<List<ShopResponse>>.Ok(shops
                .Select(x => ShopRules.ToResponse(x, usage.GetValueOrDefault(x.Id), _secrets.Get(x.Id)))
                .ToList());
        }
    }
}
