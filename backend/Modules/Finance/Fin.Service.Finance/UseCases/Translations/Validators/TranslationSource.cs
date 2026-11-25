// Quy tắc kiểm tra chữ gốc cần dịch.
using Fin.Domain.Finance.Entities;

namespace Fin.Service.Finance.UseCases.Translations.Validators
{
    /// <summary>Quy tắc chung cho chữ gốc cần dịch.</summary>
    internal static class TranslationSource
    {
        public const string Message = "Chữ gốc cần dịch không được để trống và dài tối đa 1000 ký tự.";

        /// <summary>Chữ gốc (sau khi chuẩn hóa) không trống và dài tối đa 1000 ký tự.</summary>
        public static bool IsValid(string? source)
        {
            var text = Translation.Normalize(source);
            return text.Length > 0 && text.Length <= Translation.SourceMaxLength;
        }
    }
}
