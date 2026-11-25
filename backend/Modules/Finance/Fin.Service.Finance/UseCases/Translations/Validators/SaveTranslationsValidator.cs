// Kiểm tra dữ liệu: mỗi dòng: chữ gốc không trống và ≤ 1000 ký tự, bản dịch ≤ 2000 ký tự.
using FluentValidation;
using Fin.Domain.Finance.Entities;
using Fin.Service.Finance.UseCases.Translations.Commands;

namespace Fin.Service.Finance.UseCases.Translations.Validators
{
    /// <summary>Mỗi dòng: chữ gốc không trống và ≤ 1000 ký tự, bản dịch ≤ 2000 ký tự.</summary>
    public sealed class SaveTranslationsValidator : AbstractValidator<SaveTranslationsCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public SaveTranslationsValidator()
        {
            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(x => x.Source).Must(TranslationSource.IsValid).WithMessage(TranslationSource.Message);
                item.RuleFor(x => x.De).MaximumLength(Translation.TextMaxLength)
                    .WithMessage($"Bản dịch dài tối đa {Translation.TextMaxLength} ký tự.");
            });
        }
    }
}
