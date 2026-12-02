// Handler xử lý: tạo địa chỉ trang đăng nhập Etsy (OAuth).
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>Handler MediatR: tạo địa chỉ trang đăng nhập Etsy (OAuth).</summary>
    public sealed class GetEtsyAuthorizeUrlHandler : IRequestHandler<GetEtsyAuthorizeUrlQuery, Response<string>>
    {
        private readonly EtsyShopAccess _shops;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyAuthorizeUrlHandler(EtsyShopAccess shops)
        {
            _shops = shops;
        }

        /// <summary>Tạo địa chỉ trang đăng nhập Etsy (OAuth) cho shop; shop không còn thì báo lỗi.</summary>
        public async Task<Response<string>> Handle(GetEtsyAuthorizeUrlQuery request, CancellationToken cancellationToken)
        {
            if (await _shops.ClientAsync(request.ShopId, cancellationToken) is not { } client)
            {
                return Response<string>.Fail(ErrorCodeEnum.SHP_ERR_001);
            }
            return Response<string>.Ok(await client.CreateAuthorizeUrlAsync(cancellationToken));
        }
    }
}
