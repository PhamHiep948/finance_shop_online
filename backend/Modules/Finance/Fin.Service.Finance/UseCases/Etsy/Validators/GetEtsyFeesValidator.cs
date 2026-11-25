// Kiểm tra dữ liệu: khoảng ngày xem phí quảng cáo: đúng dạng ngày, tối đa 1 năm.
using FluentValidation;
using Fin.Service.Finance.UseCases.Etsy.Queries;

namespace Fin.Service.Finance.UseCases.Etsy.Validators
{
    /// <summary>Khoảng ngày xem phí quảng cáo: đúng dạng ngày, tối đa 1 năm.</summary>
    public sealed class GetEtsyFeesValidator : AbstractValidator<GetEtsyFeesQuery>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public GetEtsyFeesValidator()
        {
            RuleFor(x => x.From).Must(EtsyDateRange.IsDate).WithMessage(EtsyDateRange.DateMessage);
            RuleFor(x => x.To).Must(EtsyDateRange.IsDate).WithMessage(EtsyDateRange.DateMessage);
            RuleFor(x => x).Must(x => EtsyDateRange.IsShortEnough(x.From, x.To)).WithMessage(EtsyDateRange.LengthMessage);
        }
    }
}
