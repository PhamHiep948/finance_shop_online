// Handler xử lý: đọc cài đặt AI và trả về trang web với key đã che.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.AiSettings.Queries.Handlers
{
    /// <summary>Handler MediatR: đọc cài đặt AI và trả về trang web với key đã che.</summary>
    public sealed class GetAiSettingsHandler : IRequestHandler<GetAiSettingsQuery, Response<AiSettingsResponse>>
    {
        private readonly IAiSettingsStore _store;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetAiSettingsHandler(IAiSettingsStore store)
        {
            _store = store;
        }

        /// <summary>Đọc cài đặt AI đang lưu, che key rồi trả về.</summary>
        public Task<Response<AiSettingsResponse>> Handle(GetAiSettingsQuery request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Response<AiSettingsResponse>.Ok(AiSettingsMapper.ToResponse(_store.Read())));
        }
    }
}
