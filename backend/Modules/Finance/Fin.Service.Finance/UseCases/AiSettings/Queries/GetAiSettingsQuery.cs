// Yêu cầu lấy cài đặt AI của trợ lý hỏi đáp (key đã che).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.AiSettings.Queries
{
    /// <summary>Yêu cầu lấy cài đặt AI của trợ lý hỏi đáp (key đã che).</summary>
    public sealed class GetAiSettingsQuery : IRequest<Response<AiSettingsResponse>>
    {
    }
}
