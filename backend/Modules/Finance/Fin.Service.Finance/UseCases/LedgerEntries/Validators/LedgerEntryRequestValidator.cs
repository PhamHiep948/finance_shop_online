// Kiểm tra dữ liệu form khoản thu / chi.
using System.Globalization;
using FluentValidation;
using Fin.Domain.Finance.Constants;
using Fin.Model.Dto.Finance.Requests;
using Fin.Service.Finance.Constants;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Validators
{
    /// <summary>
    /// Ngày đúng dạng, mô tả không trống và ≤ 500 ký tự, danh mục hợp lệ, số tiền không âm, % thuế 0–100, loại tiền
    /// USD / EUR.
    /// </summary>
    public sealed class LedgerEntryRequestValidator : AbstractValidator<LedgerEntryRequest>
    {
        /// <summary>Cố ý dùng chung một câu báo lỗi: form chỉ hiện một thông báo, giống API cũ.</summary>
        public const string Message = "Kiểm tra lại ngày, mô tả, danh mục, số tiền và thuế.";

        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public LedgerEntryRequestValidator()
        {
            RuleFor(x => x.Date)
                .Must(date => DateOnly.TryParseExact(date, FinanceConstants.IsoDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                .WithMessage(Message);
            RuleFor(x => x.Description)
                .Must(text => !string.IsNullOrWhiteSpace(text) && text.Length <= FinanceConstants.DescriptionMaxLength)
                .WithMessage(Message);
            RuleFor(x => x.CategoryId).GreaterThan(0).When(x => x.CategoryId is not null).WithMessage(Message);
            RuleFor(x => x.Amount).GreaterThanOrEqualTo(0).WithMessage(Message);
            RuleFor(x => x.TaxPercent).InclusiveBetween(0, 100).WithMessage(Message);
            RuleFor(x => x.CurrencyCode).Must(SalesValues.IsKnownCurrency).WithMessage("Loại tiền chỉ được là USD hoặc EUR.");
        }
    }
}
