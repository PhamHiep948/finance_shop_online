// Handler xử lý: ngắt kết nối Etsy (xóa token và dữ liệu giữ tạm).
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands.Handlers
{
    /// <summary>Handler MediatR: ngắt kết nối Etsy (xóa token và dữ liệu giữ tạm).</summary>
    public sealed class DisconnectEtsyHandler : IRequestHandler<DisconnectEtsyCommand, Response<bool>>
    {
        private readonly IEtsyClient _etsyClient;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public DisconnectEtsyHandler(IEtsyClient etsyClient)
        {
            _etsyClient = etsyClient;
        }

        /// <summary>Ngắt kết nối Etsy (xóa token và dữ liệu giữ tạm).</summary>
        public Task<Response<bool>> Handle(DisconnectEtsyCommand request, CancellationToken cancellationToken)
        {
            _etsyClient.Disconnect();
            return Task.FromResult(Response<bool>.Ok(true));
        }
    }
}
