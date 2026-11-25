// Yêu cầu bật / tắt đồng bộ đơn tự động và đổi chu kỳ (phút).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands
{
    /// <summary>Yêu cầu bật / tắt đồng bộ đơn tự động và đổi chu kỳ (phút).</summary>
    public sealed class ConfigureEtsyAutoSyncCommand : IRequest<Response<EtsyAutoSyncResponse>>
    {
        public bool Enabled { get; set; }
        public int IntervalMinutes { get; set; }
    }
}
