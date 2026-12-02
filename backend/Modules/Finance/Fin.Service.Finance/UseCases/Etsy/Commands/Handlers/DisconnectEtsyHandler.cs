// Handler xử lý: ngắt kết nối Etsy của một shop (xóa token và dữ liệu giữ tạm, giữ key).
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands.Handlers
{
    /// <summary>Handler MediatR: ngắt kết nối Etsy (xóa token và dữ liệu giữ tạm).</summary>
    public sealed class DisconnectEtsyHandler : IRequestHandler<DisconnectEtsyCommand, Response<bool>>
    {
        private readonly EtsyShopAccess _shops;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public DisconnectEtsyHandler(EtsyShopAccess shops)
        {
            _shops = shops;
        }

        /// <summary>Ngắt kết nối Etsy (xóa token và dữ liệu giữ tạm).</summary>
        public async Task<Response<bool>> Handle(DisconnectEtsyCommand request, CancellationToken cancellationToken)
        {
            if (await _shops.ClientAsync(request.ShopId, cancellationToken) is not { } client)
            {
                return Response<bool>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            client.Disconnect();
            return Response<bool>.Ok(true);
        }
    }
}
