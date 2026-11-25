// Handler xử lý: lấy mọi tỷ giá tự nhập theo ngày, ngày mới trước.
using System.Globalization;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using MediatR;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Queries.Handlers
{
    /// <summary>Handler MediatR: lấy mọi tỷ giá tự nhập theo ngày, ngày mới trước.</summary>
    public sealed class GetDailyRatesHandler : IRequestHandler<GetDailyRatesQuery, Response<List<FxDailyResponse>>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetDailyRatesHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Lấy mọi tỷ giá tự nhập theo ngày, ngày mới trước.</summary>
        public async Task<Response<List<FxDailyResponse>>> Handle(GetDailyRatesQuery request, CancellationToken cancellationToken)
        {
            var rates = await _unitOfWork.FxDailyRateRepository.GetAllAsync(cancellationToken);
            return Response<List<FxDailyResponse>>.Ok(rates
                .OrderByDescending(p => p.Key)
                .Select(p => new FxDailyResponse { Date = p.Key.ToString(FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture), EurToUsd = p.Value })
                .ToList());
        }
    }
}
