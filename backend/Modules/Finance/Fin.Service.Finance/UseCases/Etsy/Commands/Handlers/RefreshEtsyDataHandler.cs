// Handler xử lý: xóa dữ liệu Etsy đang giữ tạm (nút "Làm mới").
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands.Handlers
{
    /// <summary>Handler MediatR: xóa dữ liệu Etsy đang giữ tạm (nút "Làm mới").</summary>
    public sealed class RefreshEtsyDataHandler : IRequestHandler<RefreshEtsyDataCommand, Response<bool>>
    {
        private readonly IEtsyClients _etsyClients;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public RefreshEtsyDataHandler(IEtsyClients etsyClients)
        {
            _etsyClients = etsyClients;
        }

        /// <summary>Xóa dữ liệu Etsy đang giữ tạm của mọi shop (nút "Làm mới").</summary>
        public Task<Response<bool>> Handle(RefreshEtsyDataCommand request, CancellationToken cancellationToken)
        {
            _etsyClients.InvalidateAll();
            return Task.FromResult(Response<bool>.Ok(true));
        }
    }
}
