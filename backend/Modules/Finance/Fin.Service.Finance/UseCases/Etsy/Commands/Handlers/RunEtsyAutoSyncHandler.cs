// Handler xử lý: chạy đồng bộ đơn ngay: Etsy chưa sẵn sàng thì báo chưa kết nối; xong thì trả trạng thái mới.
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands.Handlers
{
    /// <summary>
    /// Handler MediatR: chạy đồng bộ đơn ngay: Etsy chưa sẵn sàng thì báo chưa kết nối; xong thì trả trạng thái mới.
    /// </summary>
    public sealed class RunEtsyAutoSyncHandler : IRequestHandler<RunEtsyAutoSyncCommand, Response<EtsyAutoSyncResponse>>
    {
        private readonly EtsyAutoSyncRunner _runner;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public RunEtsyAutoSyncHandler(EtsyAutoSyncRunner runner)
        {
            _runner = runner;
        }

        /// <summary>Chạy đồng bộ đơn ngay: Etsy chưa sẵn sàng thì báo chưa kết nối; xong thì trả trạng thái mới.</summary>
        public async Task<Response<EtsyAutoSyncResponse>> Handle(RunEtsyAutoSyncCommand request, CancellationToken cancellationToken)
        {
            if (!_runner.IsReady)
            {
                return Response<EtsyAutoSyncResponse>.Fail(ErrorCodeEnum.ETS_ERR_001);
            }

            await _runner.RunOnceAsync(cancellationToken);
            return Response<EtsyAutoSyncResponse>.Ok(_runner.Status());
        }
    }
}
