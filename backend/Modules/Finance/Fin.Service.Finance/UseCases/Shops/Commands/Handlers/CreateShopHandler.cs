// Handler xử lý: thêm shop và lưu key Etsy của shop.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Shops.Commands.Handlers
{
    /// <summary>Handler MediatR: thêm shop.</summary>
    public sealed class CreateShopHandler : IRequestHandler<CreateShopCommand, Response<ShopResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IEtsyShopSecretStore _secrets;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public CreateShopHandler(IFinanceUnitOfWork unitOfWork, IEtsyShopSecretStore secrets)
        {
            _unitOfWork = unitOfWork;
            _secrets = secrets;
        }

        /// <summary>
        /// Thêm shop. Luồng: kiểm tra trùng tên → thêm shop vào database (để có id) → có điền key / mã shop Etsy thì lưu vào
        /// file key theo id shop.
        /// </summary>
        public async Task<Response<ShopResponse>> Handle(CreateShopCommand request, CancellationToken cancellationToken)
        {
            var name = request.Name!.Trim();
            if (await _unitOfWork.ShopRepository.NameExistsAsync(name, null, cancellationToken))
            {
                return Response<ShopResponse>.Fail(ErrorCodeEnum.SHP_ERR_002, $"Shop \"{name}\" đã tồn tại.");
            }

            var shop = new Shop { Name = name, Color = ShopRules.NormalizeColor(request.Color) };
            _unitOfWork.ShopRepository.Add(shop);
            await _unitOfWork.CommitAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(request.ApiKey) || !string.IsNullOrWhiteSpace(request.SharedSecret) || !string.IsNullOrWhiteSpace(request.EtsyShopId))
            {
                _secrets.Update(shop.Id, s =>
                {
                    s.ApiKey = request.ApiKey?.Trim() ?? string.Empty;
                    s.SharedSecret = request.SharedSecret?.Trim() ?? string.Empty;
                    s.EtsyShopId = request.EtsyShopId?.Trim() ?? string.Empty;
                });
            }
            return Response<ShopResponse>.Ok(ShopRules.ToResponse(shop, 0, _secrets.Get(shop.Id)));
        }
    }
}
