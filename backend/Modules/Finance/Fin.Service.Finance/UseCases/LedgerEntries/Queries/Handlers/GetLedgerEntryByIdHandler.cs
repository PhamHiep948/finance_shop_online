// Handler xử lý: lấy một khoản theo loại và id; không có thì báo không tìm thấy.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Queries.Handlers
{
    /// <summary>Handler MediatR: lấy một khoản theo loại và id; không có thì báo không tìm thấy.</summary>
    public sealed class GetLedgerEntryByIdHandler : IRequestHandler<GetLedgerEntryByIdQuery, Response<LedgerEntryResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetLedgerEntryByIdHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Lấy một khoản theo loại và id; không có thì báo không tìm thấy.</summary>
        public async Task<Response<LedgerEntryResponse>> Handle(GetLedgerEntryByIdQuery request, CancellationToken cancellationToken)
        {
            var entry = await _unitOfWork.LedgerEntryRepository.GetResponseAsync(request.Kind, request.Id, cancellationToken);
            return entry is null ? Response<LedgerEntryResponse>.Fail(ErrorCodeEnum.LED_ERR_001) : Response<LedgerEntryResponse>.Ok(entry);
        }
    }
}
