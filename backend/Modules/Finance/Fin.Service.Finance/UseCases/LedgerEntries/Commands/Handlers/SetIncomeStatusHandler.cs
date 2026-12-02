// Handler xử lý: đổi trạng thái của một khoản thu (đơn), kể cả đơn Etsy và đơn thuộc kỳ đã khóa sổ.
using Fin.Domain.Finance.Constants;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Commands.Handlers
{
    /// <summary>Handler MediatR: đổi trạng thái của một khoản thu.</summary>
    public sealed class SetIncomeStatusHandler : IRequestHandler<SetIncomeStatusCommand, Response<LedgerEntryResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly AuditTrail _auditTrail;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public SetIncomeStatusHandler(IFinanceUnitOfWork unitOfWork, AuditTrail auditTrail)
        {
            _unitOfWork = unitOfWork;
            _auditTrail = auditTrail;
        }

        /// <summary>
        /// Đổi trạng thái đơn rồi ghi lịch sử. Trạng thái do người dùng tự chọn (không lấy từ Etsy) và không ảnh hưởng số
        /// tiền, nên đổi được cả với đơn nhập từ Etsy và đơn thuộc kỳ đã khóa sổ. Trạng thái không đổi thì không lưu gì.
        /// </summary>
        public async Task<Response<LedgerEntryResponse>> Handle(SetIncomeStatusCommand request, CancellationToken cancellationToken)
        {
            var entry = await _unitOfWork.LedgerEntryRepository.GetAsync(LedgerKinds.Income, request.IncomeId, cancellationToken);
            if (entry is null)
            {
                return Response<LedgerEntryResponse>.Fail(ErrorCodeEnum.LED_ERR_001);
            }
            if (!await _unitOfWork.OrderStatusRepository.ExistsAsync(request.StatusId, cancellationToken))
            {
                return Response<LedgerEntryResponse>.Fail(ErrorCodeEnum.STS_ERR_001);
            }

            var before = (await _unitOfWork.LedgerEntryRepository.GetResponseAsync(LedgerKinds.Income, entry.Id, cancellationToken))!;
            if (entry.StatusId == request.StatusId)
            {
                return Response<LedgerEntryResponse>.Ok(before);
            }

            entry.StatusId = request.StatusId;
            var after = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await _unitOfWork.CommitAsync(cancellationToken);
                var response = (await _unitOfWork.LedgerEntryRepository.GetResponseAsync(LedgerKinds.Income, entry.Id, cancellationToken))!;
                _auditTrail.Log(LedgerKinds.Income, entry.Id, AuditActions.Update, entry.Description, null, AuditTrail.Diff(before, response));
                return response;
            }, cancellationToken);
            return Response<LedgerEntryResponse>.Ok(after);
        }
    }
}
