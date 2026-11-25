// Handler xử lý: xóa tỷ giá tự nhập của một ngày (ngày sai dạng hoặc chưa có tỷ giá thì báo lỗi); ngày đó quay về dùng tỷ giá tháng.
using System.Globalization;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Service.Finance.Constants;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Commands.Handlers
{
    /// <summary>
    /// Handler MediatR: xóa tỷ giá tự nhập của một ngày (ngày sai dạng hoặc chưa có tỷ giá thì báo lỗi); ngày đó quay về dùng tỷ giá tháng.
    /// </summary>
    public sealed class DeleteDailyRateHandler : IRequestHandler<DeleteDailyRateCommand, Response<bool>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public DeleteDailyRateHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Xóa tỷ giá tự nhập của một ngày (ngày sai dạng hoặc chưa có tỷ giá thì báo lỗi); ngày đó quay về dùng tỷ giá tháng.
        /// </summary>
        public async Task<Response<bool>> Handle(DeleteDailyRateCommand request, CancellationToken cancellationToken)
        {
            if (!DateOnly.TryParseExact(request.Date, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                return Response<bool>.Fail(ErrorCodeEnum.FX_ERR_004);
            }
            var existing = await _unitOfWork.FxDailyRateRepository.GetAsync(date, cancellationToken);
            if (existing is null)
            {
                return Response<bool>.Fail(ErrorCodeEnum.FX_ERR_005);
            }

            _unitOfWork.FxDailyRateRepository.Remove(existing);
            await _unitOfWork.CommitAsync(cancellationToken);
            return Response<bool>.Ok(true);
        }
    }
}
