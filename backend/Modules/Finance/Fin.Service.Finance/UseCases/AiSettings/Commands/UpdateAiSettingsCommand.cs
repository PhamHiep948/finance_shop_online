// Yêu cầu lưu cài đặt AI của trợ lý hỏi đáp nhập trên trang web.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.AiSettings.Commands
{
    /// <summary>Thứ tự thử mới (bỏ trống = giữ thứ tự cũ) và cài đặt của những nhà cung cấp cần đổi.</summary>
    public sealed class UpdateAiSettingsCommand : IRequest<Response<AiSettingsResponse>>
    {
        public List<string> Order { get; set; } = [];
        public List<AiProviderSettingRequest> Providers { get; set; } = [];
    }
}
