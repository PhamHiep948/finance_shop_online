// Kiểm tra dữ liệu: mỗi lần gửi tối đa 300 chữ; mỗi chữ không trống và dài tối đa 1000 ký tự; trang (nếu có) đúng dạng.
using FluentValidation;
using Fin.Domain.Finance.Entities;
using Fin.Service.Finance.UseCases.Translations.Commands;

namespace Fin.Service.Finance.UseCases.Translations.Validators
{
    /// <summary>
    /// Mỗi lần gửi tối đa 300 chữ; mỗi chữ không trống và dài tối đa 1000 ký tự; trang (nếu có) là đường dẫn bắt đầu bằng
    /// "/", tối đa 100 ký tự, không có dấu phẩy (dấu phẩy dùng để ngăn các trang khi lưu).
    /// </summary>
    public sealed class DiscoverTranslationsValidator : AbstractValidator<DiscoverTranslationsCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public DiscoverTranslationsValidator()
        {
            RuleFor(x => x.Sources).Must(x => x.Count <= Translation.DiscoverBatchMax)
                .WithMessage($"Gửi tối đa {Translation.DiscoverBatchMax} chữ mỗi lần.");
            RuleForEach(x => x.Sources).Must(TranslationSource.IsValid).WithMessage(TranslationSource.Message);
            RuleFor(x => x.Page)
                .Must(x => string.IsNullOrWhiteSpace(x) || (x.Trim().StartsWith('/') && x.Trim().Length <= Translation.PageMaxLength && !x.Contains(',')))
                .WithMessage($"Trang phải là đường dẫn bắt đầu bằng \"/\", tối đa {Translation.PageMaxLength} ký tự, không có dấu phẩy.");
        }
    }
}
