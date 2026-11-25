// Kiểm tra dữ liệu: tháng phải có dạng yyyy-MM; tỷ giá trong khoảng 0,5 – 3 (1 EUR luôn gần 1 USD, nên bắt được lỗi gõ nhầm như 0,0005 hay 11513).
using FluentValidation;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Extensions;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.UseCases.ExchangeRates.Commands;

namespace Fin.Service.Finance.UseCases.ExchangeRates.Validators
{
    /// <summary>
    /// Tháng phải có dạng yyyy-MM; tỷ giá trong khoảng 0,5 – 3 (1 EUR luôn gần 1 USD, nên bắt được lỗi gõ nhầm như 0,0005 hay 11513).
    /// </summary>
    public sealed class SetMonthlyRateValidator : AbstractValidator<SetMonthlyRateCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public SetMonthlyRateValidator()
        {
            RuleFor(x => x.Month).Must(m => MonthKey.TryParse(m, out _)).WithMessage(ErrorCodeEnum.FX_ERR_001.GetDescription());
            RuleFor(x => x.EurToUsd)
                .InclusiveBetween(FxMonthlyRate.MinEurToUsd, FxMonthlyRate.MaxEurToUsd)
                .WithMessage("Tỷ giá 1 EUR = ? USD phải trong khoảng 0,5 – 3 (ví dụ 1,1593). Kiểm tra lại dấu phẩy / dấu chấm.");
        }
    }
}
