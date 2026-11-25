// Kiểm tra dữ liệu: mỗi lần gửi tối đa 300 chữ; mỗi chữ không trống và dài tối đa 1000 ký tự.
using FluentValidation;
using Fin.Domain.Finance.Entities;
using Fin.Service.Finance.UseCases.Translations.Commands;

namespace Fin.Service.Finance.UseCases.Translations.Validators
{
    /// <summary>Mỗi lần gửi tối đa 300 chữ; mỗi chữ không trống và dài tối đa 1000 ký tự.</summary>
    public sealed class DiscoverTranslationsValidator : AbstractValidator<DiscoverTranslationsCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public DiscoverTranslationsValidator()
        {
            RuleFor(x => x.Sources).Must(x => x.Count <= Translation.DiscoverBatchMax)
                .WithMessage($"Gửi tối đa {Translation.DiscoverBatchMax} chữ mỗi lần.");
            RuleForEach(x => x.Sources).Must(TranslationSource.IsValid).WithMessage(TranslationSource.Message);
        }
    }
}
