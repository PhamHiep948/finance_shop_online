// Kiểm tra dữ liệu: tên nhà cung cấp AI đúng, key / model không có khoảng trắng, địa chỉ API là http(s).
using FluentValidation;
using Fin.Infrastructure.Finance.Options;
using Fin.Service.Finance.UseCases.AiSettings.Commands;

namespace Fin.Service.Finance.UseCases.AiSettings.Validators
{
    /// <summary>
    /// Tên trong thứ tự thử và tên từng nhà phải là Claude, Gemini hoặc OpenAI; key và model không có khoảng trắng / xuống
    /// dòng (thường do copy thừa) và không quá dài; địa chỉ API bỏ trống hoặc là địa chỉ http / https đầy đủ.
    /// </summary>
    public sealed class UpdateAiSettingsValidator : AbstractValidator<UpdateAiSettingsCommand>
    {
        public const int MaxKeyLength = 500;
        public const int MaxModelLength = 100;
        public const int MaxBaseUrlLength = 300;

        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public UpdateAiSettingsValidator()
        {
            RuleForEach(x => x.Order).Must(n => AiProviders.Normalize(n) is not null)
                .WithMessage("Thứ tự thử chỉ gồm Claude, Gemini, OpenAI.");
            RuleForEach(x => x.Providers).ChildRules(provider =>
            {
                provider.RuleFor(p => p.Name).Must(n => AiProviders.Normalize(n) is not null)
                    .WithMessage("Nhà cung cấp AI phải là Claude, Gemini hoặc OpenAI.");
                provider.RuleFor(p => p.ApiKey).Must(k => k is null || !k.Trim().Any(char.IsWhiteSpace))
                    .WithMessage("API key không được có khoảng trắng hoặc xuống dòng, kiểm tra lại đoạn đã dán.");
                provider.RuleFor(p => p.ApiKey).Must(k => k is null || k.Trim().Length <= MaxKeyLength)
                    .WithMessage($"API key dài quá {MaxKeyLength} ký tự.");
                provider.RuleFor(p => p.Model).Must(m => m is null || !m.Trim().Any(char.IsWhiteSpace))
                    .WithMessage("Tên model không được có khoảng trắng.");
                provider.RuleFor(p => p.Model).Must(m => m is null || m.Trim().Length <= MaxModelLength)
                    .WithMessage($"Tên model dài quá {MaxModelLength} ký tự.");
                provider.RuleFor(p => p.BaseUrl).Must(IsHttpUrl)
                    .WithMessage("Địa chỉ API phải bắt đầu bằng http:// hoặc https://, ví dụ https://api.openai.com/v1.");
            });
        }

        /// <summary>Địa chỉ API bỏ trống, hoặc là địa chỉ http / https đầy đủ và không quá dài.</summary>
        private static bool IsHttpUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return true;
            }
            var value = url.Trim();
            return value.Length <= MaxBaseUrlLength
                && Uri.TryCreate(value, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
        }
    }
}
