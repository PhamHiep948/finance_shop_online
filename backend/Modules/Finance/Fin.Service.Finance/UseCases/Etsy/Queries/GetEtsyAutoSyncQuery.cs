// Yêu cầu lấy trạng thái đồng bộ Etsy tự động.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries
{
    /// <summary>Yêu cầu lấy trạng thái đồng bộ Etsy tự động.</summary>
    public sealed class GetEtsyAutoSyncQuery : IRequest<Response<EtsyAutoSyncResponse>>
    {
    }
}
