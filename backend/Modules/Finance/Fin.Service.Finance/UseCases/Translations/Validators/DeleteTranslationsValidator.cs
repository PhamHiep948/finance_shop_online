// Kiểm tra dữ liệu: mỗi lần xóa tối đa 300 chữ.
using FluentValidation;
using Fin.Domain.Finance.Entities;
using Fin.Service.Finance.UseCases.Translations.Commands;

namespace Fin.Service.Finance.UseCases.Translations.Validators
{
    /// <summary>Mỗi lần xóa tối đa 300 chữ.</summary>
    public sealed class DeleteTranslationsValidator : AbstractValidator<DeleteTranslationsCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public DeleteTranslationsValidator()
        {
            RuleFor(x => x.Sources).Must(x => x.Count <= Translation.DiscoverBatchMax)
                .WithMessage($"Gửi tối đa {Translation.DiscoverBatchMax} chữ mỗi lần.");
        }
    }
}
