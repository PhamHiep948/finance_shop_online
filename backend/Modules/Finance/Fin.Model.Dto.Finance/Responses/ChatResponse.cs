// Câu trả lời của trợ lý hỏi đáp.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Câu trả lời (chữ) cho câu hỏi mới nhất và tên nhà cung cấp AI đã trả lời (Claude, Gemini, OpenAI).</summary>
    public sealed class ChatResponse
    {
        public string Reply { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
    }
}
