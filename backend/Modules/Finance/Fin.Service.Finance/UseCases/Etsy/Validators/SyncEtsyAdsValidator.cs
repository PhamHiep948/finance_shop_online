// Kiểm tra dữ liệu: khoảng ngày cập nhật phí quảng cáo: đúng dạng ngày, tối đa 1 năm.
using FluentValidation;
using Fin.Service.Finance.UseCases.Etsy.Commands;

namespace Fin.Service.Finance.UseCases.Etsy.Validators
{
    /// <summary>Khoảng ngày cập nhật phí quảng cáo: đúng dạng ngày, tối đa 1 năm.</summary>
    public sealed class SyncEtsyAdsValidator : AbstractValidator<SyncEtsyAdsCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public SyncEtsyAdsValidator()
        {
            RuleFor(x => x.From).Must(EtsyDateRange.IsDate).WithMessage(EtsyDateRange.DateMessage);
            RuleFor(x => x.To).Must(EtsyDateRange.IsDate).WithMessage(EtsyDateRange.DateMessage);
            RuleFor(x => x).Must(x => EtsyDateRange.IsShortEnough(x.From, x.To)).WithMessage(EtsyDateRange.LengthMessage);
        }
    }
}
