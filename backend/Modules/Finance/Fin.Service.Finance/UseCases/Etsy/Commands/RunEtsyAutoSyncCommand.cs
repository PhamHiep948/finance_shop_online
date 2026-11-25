// Yêu cầu chạy đồng bộ đơn Etsy ngay (nút "Chạy ngay").
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands
{
    /// <summary>Yêu cầu chạy đồng bộ đơn Etsy ngay (nút "Chạy ngay").</summary>
    public sealed class RunEtsyAutoSyncCommand : IRequest<Response<EtsyAutoSyncResponse>>
    {
    }
}
