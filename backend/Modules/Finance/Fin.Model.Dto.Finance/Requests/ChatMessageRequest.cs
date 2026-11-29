// Một tin nhắn trong hội thoại với trợ lý hỏi đáp.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Một tin nhắn: `Role` là "user" (người dùng hỏi) hoặc "assistant" (trợ lý đã trả lời), `Content` là nội dung chữ.</summary>
    public sealed class ChatMessageRequest
    {
        public string Role { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
    }
}
