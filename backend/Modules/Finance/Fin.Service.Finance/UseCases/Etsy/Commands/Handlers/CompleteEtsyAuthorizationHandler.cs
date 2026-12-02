// Handler xử lý: hoàn tất đăng nhập Etsy của một shop: đổi code lấy token và lưu lại.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands.Handlers
{
    /// <summary>Handler MediatR: hoàn tất đăng nhập Etsy của một shop: đổi code lấy token và lưu lại.</summary>
    public sealed class CompleteEtsyAuthorizationHandler : IRequestHandler<CompleteEtsyAuthorizationCommand, Response<long>>
    {
        private readonly IEtsyClients _etsyClients;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public CompleteEtsyAuthorizationHandler(IEtsyClients etsyClients)
        {
            _etsyClients = etsyClients;
        }

        /// <summary>Hoàn tất đăng nhập Etsy: tìm shop theo state, đổi code lấy token và lưu lại; trả về id shop.</summary>
        public async Task<Response<long>> Handle(CompleteEtsyAuthorizationCommand request, CancellationToken cancellationToken)
        {
            return Response<long>.Ok(await _etsyClients.CompleteAuthorizationAsync(request.Code, request.State, cancellationToken));
        }
    }
}
