// Handler xử lý: trả cấu hình chung cho frontend (hiện có cấu hình khóa sổ).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Settings.Queries.Handlers
{
    /// <summary>Handler MediatR: trả cấu hình chung cho frontend (hiện có cấu hình khóa sổ).</summary>
    public sealed class GetSettingsHandler : IRequestHandler<GetSettingsQuery, Response<SettingsResponse>>
    {
        private readonly PeriodLockPolicy _periodLock;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetSettingsHandler(PeriodLockPolicy periodLock)
        {
            _periodLock = periodLock;
        }

        /// <summary>Trả cấu hình chung cho frontend (hiện có cấu hình khóa sổ).</summary>
        public Task<Response<SettingsResponse>> Handle(GetSettingsQuery request, CancellationToken cancellationToken)
        {
            return Task.FromResult(Response<SettingsResponse>.Ok(new SettingsResponse { PeriodLock = _periodLock.ToResponse() }));
        }
    }
}
