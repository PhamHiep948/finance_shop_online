// Vai của một tin nhắn trong khung chat hỏi đáp và giới hạn độ dài hội thoại.
namespace Fin.Domain.Finance.Constants
{
    /// <summary>Vai của tin nhắn: "user" (người dùng hỏi) hoặc "assistant" (trợ lý trả lời), cùng các giới hạn của hội thoại.</summary>
    public static class ChatRoles
    {
        public const string User = "user";
        public const string Assistant = "assistant";

        /// <summary>Số tin nhắn tối đa gửi lên mỗi lần (cả câu hỏi và câu trả lời trước đó), để hội thoại không quá dài và tốn tiền.</summary>
        public const int MaxMessages = 40;

        /// <summary>Số ký tự tối đa của một tin nhắn.</summary>
        public const int MaxContentLength = 4000;

        /// <summary>Vai có hợp lệ không ("user" hoặc "assistant").</summary>
        public static bool IsValid(string? role) => role is User or Assistant;
    }
}
