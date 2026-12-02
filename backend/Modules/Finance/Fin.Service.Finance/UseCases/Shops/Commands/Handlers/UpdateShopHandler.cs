// Handler xử lý: sửa tên, màu, key Etsy của shop.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Shops.Commands.Handlers
{
    /// <summary>Handler MediatR: sửa shop.</summary>
    public sealed class UpdateShopHandler : IRequestHandler<UpdateShopCommand, Response<ShopResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IEtsyShopSecretStore _secrets;
        private readonly IEtsyClients _etsyClients;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public UpdateShopHandler(IFinanceUnitOfWork unitOfWork, IEtsyShopSecretStore secrets, IEtsyClients etsyClients)
        {
            _unitOfWork = unitOfWork;
            _secrets = secrets;
            _etsyClients = etsyClients;
        }

        /// <summary>
        /// Sửa shop. Luồng: tìm shop → đổi tên (kiểm tra trùng) / màu nếu có gửi → cập nhật key trong file: ApiKey,
        /// SharedSecret gửi kèm thì thay (để trống giữ nguyên); đổi sang ApiKey khác hoặc đổi mã shop Etsy thì bỏ token cũ
        /// (token cấp cho app / shop cũ không dùng được nữa) và xóa dữ liệu giữ tạm, người dùng bấm "Kết nối Etsy" lại.
        /// </summary>
        public async Task<Response<ShopResponse>> Handle(UpdateShopCommand request, CancellationToken cancellationToken)
        {
            var shop = await _unitOfWork.ShopRepository.GetByIdAsync(request.Id, cancellationToken);
            if (shop is null)
            {
                return Response<ShopResponse>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            if (request.Name is not null)
            {
                var name = request.Name.Trim();
                if (await _unitOfWork.ShopRepository.NameExistsAsync(name, shop.Id, cancellationToken))
                {
                    return Response<ShopResponse>.Fail(ErrorCodeEnum.SHP_ERR_002, $"Shop \"{name}\" đã tồn tại.");
                }
                shop.Name = name;
            }
            if (request.Color is not null)
            {
                shop.Color = ShopRules.NormalizeColor(request.Color);
            }
            await _unitOfWork.CommitAsync(cancellationToken);

            var apiKey = request.ApiKey?.Trim() ?? string.Empty;
            var secret = request.SharedSecret?.Trim() ?? string.Empty;
            var etsyShopId = request.EtsyShopId?.Trim();
            if (apiKey.Length > 0 || secret.Length > 0 || etsyShopId is not null)
            {
                var current = _secrets.Get(shop.Id);
                var newApp = apiKey.Length > 0 && apiKey != current?.ApiKey.Trim();
                var newShop = etsyShopId is not null && etsyShopId != (current?.EtsyShopId.Trim() ?? string.Empty);
                _secrets.Update(shop.Id, s =>
                {
                    s.ApiKey = apiKey.Length > 0 ? apiKey : s.ApiKey;
                    s.SharedSecret = secret.Length > 0 ? secret : s.SharedSecret;
                    s.EtsyShopId = etsyShopId ?? s.EtsyShopId;
                    s.Token = newApp || newShop ? null : s.Token;
                });
                _etsyClients.For(shop.Id).InvalidateCache();
            }

            var used = (await _unitOfWork.ShopRepository.CountEntriesAsync(cancellationToken)).GetValueOrDefault(shop.Id);
            return Response<ShopResponse>.Ok(ShopRules.ToResponse(shop, used, _secrets.Get(shop.Id)));
        }
    }
}
