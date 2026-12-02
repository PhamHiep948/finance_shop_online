// Handler xử lý: xóa trạng thái đơn, các đơn đang dùng chuyển sang trạng thái mặc định.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Commands.Handlers
{
    /// <summary>Handler MediatR: xóa trạng thái đơn.</summary>
    public sealed class DeleteOrderStatusHandler : IRequestHandler<DeleteOrderStatusCommand, Response<bool>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public DeleteOrderStatusHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Xóa trạng thái đơn. Không xóa được trạng thái mặc định (đơn mới cần có trạng thái). Các đơn đang ở trạng thái
        /// này (kể cả trong thùng rác) chuyển sang trạng thái mặc định rồi mới xóa, trong một transaction.
        /// </summary>
        public async Task<Response<bool>> Handle(DeleteOrderStatusCommand request, CancellationToken cancellationToken)
        {
            var status = await _unitOfWork.OrderStatusRepository.GetByIdAsync(request.Id, cancellationToken);
            if (status is null)
            {
                return Response<bool>.Fail(ErrorCodeEnum.STS_ERR_001);
            }
            var defaultId = await _unitOfWork.OrderStatusRepository.GetDefaultIdAsync(cancellationToken);
            if (status.IsDefault || defaultId == status.Id || defaultId is null)
            {
                return Response<bool>.Fail(ErrorCodeEnum.STS_ERR_003,
                    "Không xóa được trạng thái mặc định. Hãy chọn trạng thái khác làm mặc định trước.");
            }

            return Response<bool>.Ok(await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                await _unitOfWork.OrderStatusRepository.MoveEntriesAsync(status.Id, defaultId.Value, cancellationToken);
                _unitOfWork.OrderStatusRepository.Remove(status);
                await _unitOfWork.CommitAsync(cancellationToken);
                return true;
            }, cancellationToken));
        }
    }
}
