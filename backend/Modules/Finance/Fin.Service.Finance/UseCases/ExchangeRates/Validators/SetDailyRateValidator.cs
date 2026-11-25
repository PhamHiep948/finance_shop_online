// Kiểm tra dữ liệu: ngày phải có dạng yyyy-MM-dd; tỷ giá trong khoảng 0,5 – 3 như tỷ giá tháng (bắt lỗi gõ nhầm như 0,0005 hay 11513).
using System.Globalization;
using FluentValidation;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Extensions;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.UseCases.ExchangeRates.Commands;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Validators
{
    /// <summary>
    /// Ngày phải có dạng yyyy-MM-dd; tỷ giá trong khoảng 0,5 – 3 như tỷ giá tháng (bắt lỗi gõ nhầm như 0,0005 hay 11513).
    /// </summary>
    public sealed class SetDailyRateValidator : AbstractValidator<SetDailyRateCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public SetDailyRateValidator()
        {
            RuleFor(x => x.Date)
                .Must(d => DateOnly.TryParseExact(d, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                .WithMessage(ErrorCodeEnum.FX_ERR_004.GetDescription());
            RuleFor(x => x.EurToUsd)
                .InclusiveBetween(FxMonthlyRate.MinEurToUsd, FxMonthlyRate.MaxEurToUsd)
                .WithMessage("Tỷ giá 1 EUR = ? USD phải trong khoảng 0,5 – 3 (ví dụ 1,1593). Kiểm tra lại dấu phẩy / dấu chấm.");
        }
    }
}
