// Handler xử lý: hoàn tất đăng nhập Etsy: đổi code lấy token và lưu lại.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands.Handlers
{
    /// <summary>Handler MediatR: hoàn tất đăng nhập Etsy: đổi code lấy token và lưu lại.</summary>
    public sealed class CompleteEtsyAuthorizationHandler : IRequestHandler<CompleteEtsyAuthorizationCommand, Response<bool>>
    {
        private readonly IEtsyClient _etsyClient;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public CompleteEtsyAuthorizationHandler(IEtsyClient etsyClient)
        {
            _etsyClient = etsyClient;
        }

        /// <summary>Hoàn tất đăng nhập Etsy: đổi code lấy token và lưu lại.</summary>
        public async Task<Response<bool>> Handle(CompleteEtsyAuthorizationCommand request, CancellationToken cancellationToken)
        {
            await _etsyClient.CompleteAuthorizationAsync(request.Code, request.State, cancellationToken);
            return Response<bool>.Ok(true);
        }
    }
}
