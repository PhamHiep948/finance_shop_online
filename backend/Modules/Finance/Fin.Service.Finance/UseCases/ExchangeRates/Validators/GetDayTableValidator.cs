// Kiểm tra dữ liệu: tháng của lịch tỷ giá phải có dạng yyyy-MM.
using FluentValidation;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Extensions;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.UseCases.ExchangeRates.Queries;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Validators
{
    /// <summary>Tháng của lịch tỷ giá phải có dạng yyyy-MM.</summary>
    public sealed class GetDayTableValidator : AbstractValidator<GetDayTableQuery>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public GetDayTableValidator()
        {
            RuleFor(x => x.Month).Must(m => MonthKey.TryParse(m, out _)).WithMessage(ErrorCodeEnum.FX_ERR_001.GetDescription());
        }
    }
}
