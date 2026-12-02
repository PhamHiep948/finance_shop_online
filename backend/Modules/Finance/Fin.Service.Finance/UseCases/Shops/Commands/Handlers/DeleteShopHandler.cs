// Handler xử lý: xóa shop không còn khoản nào, kèm key / token Etsy của shop.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Shops.Commands.Handlers
{
    /// <summary>Handler MediatR: xóa shop.</summary>
    public sealed class DeleteShopHandler : IRequestHandler<DeleteShopCommand, Response<bool>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IEtsyClients _etsyClients;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public DeleteShopHandler(IFinanceUnitOfWork unitOfWork, IEtsyClients etsyClients)
        {
            _unitOfWork = unitOfWork;
            _etsyClients = etsyClients;
        }

        /// <summary>
        /// Xóa shop. Shop còn khoản thu / chi (kể cả trong thùng rác) thì không xóa, để không mất thông tin khoản đó thuộc
        /// shop nào. Xóa xong thì quên luôn key, token và dữ liệu Etsy giữ tạm của shop.
        /// </summary>
        public async Task<Response<bool>> Handle(DeleteShopCommand request, CancellationToken cancellationToken)
        {
            var shop = await _unitOfWork.ShopRepository.GetByIdAsync(request.Id, cancellationToken);
            if (shop is null)
            {
                return Response<bool>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            if (await _unitOfWork.ShopRepository.HasEntriesAsync(shop.Id, cancellationToken))
            {
                return Response<bool>.Fail(ErrorCodeEnum.SHP_ERR_003,
                    $"Shop \"{shop.Name}\" còn khoản thu / chi (kể cả trong thùng rác), không xóa được.");
            }

            _unitOfWork.ShopRepository.Remove(shop);
            await _unitOfWork.CommitAsync(cancellationToken);
            _etsyClients.Forget(shop.Id);
            return Response<bool>.Ok(true);
        }
    }
}
