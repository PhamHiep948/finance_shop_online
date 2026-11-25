// Kiểm tra dữ liệu: khoảng ngày lấy đơn Etsy phải là hai ngày hợp lệ.
using System.Globalization;
using FluentValidation;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.UseCases.Etsy.Queries;

namespace Fin.Service.Finance.UseCases.Etsy.Validators
{
    /// <summary>Khoảng ngày lấy đơn phải là hai ngày dạng yyyy-MM-dd (độ dài kiểm tra trong handler).</summary>
    public sealed class GetEtsyOrdersValidator : AbstractValidator<GetEtsyOrdersQuery>
    {
        private const string Message = "Hãy chọn khoảng ngày cần lấy đơn.";

        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public GetEtsyOrdersValidator()
        {
            RuleFor(x => x.From).Must(IsDate).WithMessage(Message);
            RuleFor(x => x.To).Must(IsDate).WithMessage(Message);
        }

        /// <summary>Đúng dạng yyyy-MM-dd không.</summary>
        private static bool IsDate(string? value) =>
            DateOnly.TryParseExact(value, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }
}
