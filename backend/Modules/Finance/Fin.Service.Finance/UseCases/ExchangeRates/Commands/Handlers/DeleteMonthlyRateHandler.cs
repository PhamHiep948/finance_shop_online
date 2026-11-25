// Handler xử lý: xóa tỷ giá tự nhập của một tháng (chưa có thì báo lỗi); tháng đó quay về mặc định 1 EUR = 1 USD.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Commands.Handlers
{
    /// <summary>
    /// Handler MediatR: xóa tỷ giá tự nhập của một tháng (chưa có thì báo lỗi); tháng đó quay về mặc định 1 EUR = 1 USD.
    /// </summary>
    public sealed class DeleteMonthlyRateHandler : IRequestHandler<DeleteMonthlyRateCommand, Response<bool>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public DeleteMonthlyRateHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Xóa tỷ giá tự nhập của một tháng (chưa có thì báo lỗi); tháng đó quay về mặc định 1 EUR = 1 USD.</summary>
        public async Task<Response<bool>> Handle(DeleteMonthlyRateCommand request, CancellationToken cancellationToken)
        {
            var existing = await _unitOfWork.FxMonthlyRateRepository.GetAsync(request.Month, cancellationToken);
            if (existing is null)
            {
                return Response<bool>.Fail(ErrorCodeEnum.FX_ERR_003);
            }

            _unitOfWork.FxMonthlyRateRepository.Remove(existing);
            await _unitOfWork.CommitAsync(cancellationToken);
            return Response<bool>.Ok(true);
        }
    }
}
