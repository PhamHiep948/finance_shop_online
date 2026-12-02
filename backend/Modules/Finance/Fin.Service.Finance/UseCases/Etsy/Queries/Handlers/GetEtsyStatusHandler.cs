// Handler xử lý: trả trạng thái key và kết nối Etsy.
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>Handler MediatR: trả trạng thái key và kết nối Etsy.</summary>
    public sealed class GetEtsyStatusHandler : IRequestHandler<GetEtsyStatusQuery, Response<EtsyStatusResponse>>
    {
        private readonly EtsyShopAccess _shops;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyStatusHandler(EtsyShopAccess shops)
        {
            _shops = shops;
        }

        /// <summary>Trả trạng thái key và kết nối Etsy của shop.</summary>
        public async Task<Response<EtsyStatusResponse>> Handle(GetEtsyStatusQuery request, CancellationToken cancellationToken)
        {
            if (await _shops.ClientAsync(request.ShopId, cancellationToken) is not { } client)
            {
                return Response<EtsyStatusResponse>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            var status = await client.GetStatusAsync(cancellationToken);
            return Response<EtsyStatusResponse>.Ok(new EtsyStatusResponse
            {
                Configured = status.Configured,
                KeyError = status.KeyError,
                Connected = status.Connected,
                ShopId = status.ShopId,
                RedirectUri = status.RedirectUri,
                Ready = status.Ready,
            });
        }
    }
}
