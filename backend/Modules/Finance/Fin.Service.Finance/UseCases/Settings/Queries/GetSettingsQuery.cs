// Yêu cầu lấy cấu hình chung cho frontend.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Settings.Queries
{
    /// <summary>Yêu cầu lấy cấu hình chung cho frontend.</summary>
    public sealed class GetSettingsQuery : IRequest<Response<SettingsResponse>>
    {
    }
}
