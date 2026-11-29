// Hội thoại gửi lên trợ lý hỏi đáp: các tin nhắn trước đó và câu hỏi mới ở cuối.
namespace Fin.Model.Dto.Finance.Requests
{
    /// <summary>Toàn bộ hội thoại theo thứ tự thời gian; tin nhắn cuối là câu hỏi mới của người dùng.</summary>
    public sealed class ChatRequest
    {
        public List<ChatMessageRequest> Messages { get; set; } = [];
    }
}
