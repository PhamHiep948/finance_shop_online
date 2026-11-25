// Handler xử lý: bật / tắt đồng bộ đơn tự động, đổi chu kỳ và trả trạng thái mới.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands.Handlers
{
    /// <summary>Handler MediatR: bật / tắt đồng bộ đơn tự động, đổi chu kỳ và trả trạng thái mới.</summary>
    public sealed class ConfigureEtsyAutoSyncHandler : IRequestHandler<ConfigureEtsyAutoSyncCommand, Response<EtsyAutoSyncResponse>>
    {
        private readonly EtsyAutoSyncRunner _runner;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public ConfigureEtsyAutoSyncHandler(EtsyAutoSyncRunner runner)
        {
            _runner = runner;
        }

        /// <summary>Bật / tắt đồng bộ đơn tự động, đổi chu kỳ và trả trạng thái mới.</summary>
        public Task<Response<EtsyAutoSyncResponse>> Handle(ConfigureEtsyAutoSyncCommand request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Response<EtsyAutoSyncResponse>.Ok(_runner.Configure(request.Enabled, request.IntervalMinutes)));
        }
    }
}
