// Handler xử lý: đánh dấu một khoản chi là "Đã kiểm tra" (khóa lại) hoặc bỏ kiểm tra để sửa được.
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Commands.Handlers
{
    /// <summary>Handler MediatR: đặt trạng thái kiểm tra của một khoản chi.</summary>
    public sealed class SetExpenseCheckedHandler : IRequestHandler<SetExpenseCheckedCommand, Response<LedgerEntryResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly AuditTrail _auditTrail;
        private readonly TimeProvider _timeProvider;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public SetExpenseCheckedHandler(IFinanceUnitOfWork unitOfWork, AuditTrail auditTrail, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _auditTrail = auditTrail;
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Đánh dấu đã kiểm tra: chỉ được khi khoản chi đủ mọi mục bắt buộc (<see cref="ExpenseCheck"/>), thiếu thì báo lỗi kèm
        /// tên các mục còn thiếu. Bỏ kiểm tra: luôn được, để người dùng sửa lại rồi kiểm tra lần nữa. Cả hai đều làm được với
        /// khoản thuộc kỳ đã khóa sổ (không đổi số tiền hay chứng từ) và được ghi vào lịch sử. Trạng thái không đổi thì không
        /// lưu gì.
        /// </summary>
        public async Task<Response<LedgerEntryResponse>> Handle(SetExpenseCheckedCommand request, CancellationToken cancellationToken)
        {
            var entry = await _unitOfWork.LedgerEntryRepository.GetAsync(LedgerKinds.Expense, request.ExpenseId, cancellationToken);
            if (entry is null)
            {
                return Response<LedgerEntryResponse>.Fail(ErrorCodeEnum.LED_ERR_001);
            }

            var before = (await _unitOfWork.LedgerEntryRepository.GetResponseAsync(LedgerKinds.Expense, entry.Id, cancellationToken))!;
            if (entry.IsChecked == request.Checked)
            {
                return Response<LedgerEntryResponse>.Ok(before);
            }
            if (request.Checked && before.MissingForCheck.Count > 0)
            {
                return Response<LedgerEntryResponse>.Fail(ErrorCodeEnum.LED_ERR_005,
                    $"Khoản chi còn thiếu: {ExpenseCheck.Labels(before.MissingForCheck)}. Nhập đủ rồi mới đánh dấu đã kiểm tra được.");
            }

            entry.CheckedAt = request.Checked ? _timeProvider.GetLocalNow().DateTime : null;
            var after = await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await _unitOfWork.CommitAsync(cancellationToken);
                var response = (await _unitOfWork.LedgerEntryRepository.GetResponseAsync(LedgerKinds.Expense, entry.Id, cancellationToken))!;
                _auditTrail.Log(LedgerKinds.Expense, entry.Id, AuditActions.Update, entry.Description,
                    request.Checked ? "Đánh dấu đã kiểm tra" : "Bỏ kiểm tra", AuditTrail.Diff(before, response));
                return response;
            }, cancellationToken);
            return Response<LedgerEntryResponse>.Ok(after);
        }
    }
}
