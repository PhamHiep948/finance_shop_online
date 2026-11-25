// Một dòng trong từ điển dịch giao diện.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Chữ gốc tiếng Việt, bản dịch tiếng Đức, có bỏ qua (không dịch) hay không.</summary>
    public sealed class TranslationResponse
    {
        public string Source { get; set; } = string.Empty;
        public string? De { get; set; }
        public bool Ignored { get; set; }
    }
}
