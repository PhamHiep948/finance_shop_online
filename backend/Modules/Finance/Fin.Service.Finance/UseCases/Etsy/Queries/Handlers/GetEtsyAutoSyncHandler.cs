// Handler xử lý: trả trạng thái đồng bộ Etsy tự động.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries.Handlers
{
    /// <summary>Handler MediatR: trả trạng thái đồng bộ Etsy tự động.</summary>
    public sealed class GetEtsyAutoSyncHandler : IRequestHandler<GetEtsyAutoSyncQuery, Response<EtsyAutoSyncResponse>>
    {
        private readonly EtsyAutoSyncRunner _runner;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetEtsyAutoSyncHandler(EtsyAutoSyncRunner runner)
        {
            _runner = runner;
        }

        /// <summary>Trả trạng thái đồng bộ Etsy tự động.</summary>
        public Task<Response<EtsyAutoSyncResponse>> Handle(GetEtsyAutoSyncQuery request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Response<EtsyAutoSyncResponse>.Ok(_runner.Status()));
        }
    }
}
