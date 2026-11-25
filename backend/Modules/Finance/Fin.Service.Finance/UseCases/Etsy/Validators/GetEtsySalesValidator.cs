// Kiểm tra dữ liệu: khoảng ngày xem doanh số: đúng dạng ngày, tối đa 1 năm.
using FluentValidation;
using Fin.Service.Finance.UseCases.Etsy.Queries;

namespace Fin.Service.Finance.UseCases.Etsy.Validators
{
    /// <summary>Khoảng ngày xem doanh số: đúng dạng ngày, tối đa 1 năm.</summary>
    public sealed class GetEtsySalesValidator : AbstractValidator<GetEtsySalesQuery>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public GetEtsySalesValidator()
        {
            RuleFor(x => x.From).Must(EtsyDateRange.IsDate).WithMessage(EtsyDateRange.DateMessage);
            RuleFor(x => x.To).Must(EtsyDateRange.IsDate).WithMessage(EtsyDateRange.DateMessage);
            RuleFor(x => x).Must(x => EtsyDateRange.IsShortEnough(x.From, x.To)).WithMessage(EtsyDateRange.LengthMessage);
        }
    }
}
