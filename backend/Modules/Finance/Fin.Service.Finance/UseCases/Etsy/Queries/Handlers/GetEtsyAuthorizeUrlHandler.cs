// Handler xử lý: tạo địa chỉ trang đăng nhập Etsy (OAuth).
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>Handler MediatR: tạo địa chỉ trang đăng nhập Etsy (OAuth).</summary>
    public sealed class GetEtsyAuthorizeUrlHandler : IRequestHandler<GetEtsyAuthorizeUrlQuery, Response<string>>
    {
        private readonly IEtsyClient _etsyClient;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyAuthorizeUrlHandler(IEtsyClient etsyClient)
        {
            _etsyClient = etsyClient;
        }

        /// <summary>Tạo địa chỉ trang đăng nhập Etsy (OAuth).</summary>
        public async Task<Response<string>> Handle(GetEtsyAuthorizeUrlQuery request, CancellationToken cancellationToken)
        {
            return Response<string>.Ok(await _etsyClient.CreateAuthorizeUrlAsync(cancellationToken));
        }
    }
}
