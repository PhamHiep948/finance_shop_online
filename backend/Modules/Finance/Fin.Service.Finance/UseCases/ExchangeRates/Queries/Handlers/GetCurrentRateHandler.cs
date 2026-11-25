// Handler xử lý: tỷ giá dùng hôm nay: tỷ giá tự nhập cho hôm nay, không có thì của tháng này, không có nữa thì tỷ giá tham chiếu ECB.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Queries.Handlers
{
    /// <summary>
    /// Handler MediatR: tỷ giá dùng hôm nay: tỷ giá tự nhập cho hôm nay, không có thì của tháng này, không có nữa thì tỷ giá tham chiếu ECB.
    /// </summary>
    public sealed class GetCurrentRateHandler : IRequestHandler<GetCurrentRateQuery, Response<FxCurrentResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IEcbRateProvider _ecbRates;
        private readonly TimeProvider _timeProvider;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetCurrentRateHandler(IFinanceUnitOfWork unitOfWork, IEcbRateProvider ecbRates, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _ecbRates = ecbRates;
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Tỷ giá dùng hôm nay: tỷ giá tự nhập cho hôm nay, không có thì của tháng này, không có nữa thì tỷ giá tham chiếu ECB.
        /// </summary>
        public async Task<Response<FxCurrentResponse>> Handle(GetCurrentRateQuery request, CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var todayRate = await _unitOfWork.FxDailyRateRepository.GetAsync(today, cancellationToken);
            if (todayRate is { EurToUsd: > 0 })
            {
                return Response<FxCurrentResponse>.Ok(new FxCurrentResponse
                {
                    EurToUsd = todayRate.EurToUsd,
                    UsdToEur = decimal.Round(1 / todayRate.EurToUsd, 6),
                    Date = today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                    Auto = false,
                    Manual = true,
                });
            }
            var month = MonthKey.Of(today);
            var manual = await _unitOfWork.FxMonthlyRateRepository.GetAsync(month, cancellationToken);
            if (manual is { EurToUsd: > 0 })
            {
                return Response<FxCurrentResponse>.Ok(new FxCurrentResponse
                {
                    EurToUsd = manual.EurToUsd,
                    UsdToEur = decimal.Round(1 / manual.EurToUsd, 6),
                    Date = month,
                    Auto = false,
                    Manual = true,
                });
            }

            var latest = await _ecbRates.GetLatestAsync(cancellationToken);
            return Response<FxCurrentResponse>.Ok(new FxCurrentResponse
            {
                EurToUsd = latest.EurToUsd,
                UsdToEur = decimal.Round(1 / latest.EurToUsd, 6),
                Date = latest.Date,
                Auto = latest.Auto,
                Manual = false,
            });
        }
    }
}
