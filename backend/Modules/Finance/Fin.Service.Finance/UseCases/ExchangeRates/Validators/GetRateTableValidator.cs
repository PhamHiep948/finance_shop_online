// Kiểm tra dữ liệu: tháng đầu và tháng cuối của bảng tỷ giá phải có dạng yyyy-MM.
using FluentValidation;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Extensions;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.UseCases.ExchangeRates.Queries;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Validators
{
    /// <summary>Tháng đầu và tháng cuối của bảng tỷ giá phải có dạng yyyy-MM.</summary>
    public sealed class GetRateTableValidator : AbstractValidator<GetRateTableQuery>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public GetRateTableValidator()
        {
            RuleFor(x => x.From).Must(m => MonthKey.TryParse(m, out _)).WithMessage(ErrorCodeEnum.FX_ERR_001.GetDescription());
            RuleFor(x => x.To).Must(m => MonthKey.TryParse(m, out _)).WithMessage(ErrorCodeEnum.FX_ERR_001.GetDescription());
        }
    }
}
