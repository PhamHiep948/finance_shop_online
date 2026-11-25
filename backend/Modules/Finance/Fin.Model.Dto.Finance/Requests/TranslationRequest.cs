// Dữ liệu lưu bản dịch của một đoạn chữ giao diện.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Chữ gốc tiếng Việt, bản dịch tiếng Đức, và có bỏ qua (không dịch) hay không.</summary>
    public sealed class TranslationRequest
    {
        public string Source { get; set; } = string.Empty;
        public string? De { get; set; }
        public bool Ignored { get; set; }
    }
}
