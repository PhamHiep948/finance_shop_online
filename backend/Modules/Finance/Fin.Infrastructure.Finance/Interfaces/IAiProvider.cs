// Một nhà cung cấp AI (Claude, Gemini, OpenAI-compatible) trả lời hội thoại của trợ lý hỏi đáp.
using Fin.Model.Dto.Finance.Requests;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Gọi một nhà cung cấp AI cụ thể; AiChatClient chọn nhà theo thứ tự cấu hình và chuyển nhà khi lỗi.</summary>
    public interface IAiProvider
    {
        /// <summary>Tên nhà cung cấp (khớp với tên trong `Ai:Order`), hiện kèm câu trả lời và câu báo lỗi.</summary>
        string Name { get; }

        /// <summary>Đã điền đủ key và model chưa (đọc cấu hình hiện tại nên sửa file là có hiệu lực ngay).</summary>
        bool IsConfigured { get; }

        /// <summary>
        /// Gửi lời dặn hệ thống và hội thoại, trả về chữ AI trả lời. Lỗi báo bằng AiException với câu báo tiếng Việt không
        /// kèm tên nhà cung cấp (AiChatClient tự thêm tên).
        /// </summary>
        Task<string> AskAsync(string system, IReadOnlyList<ChatMessageRequest> messages, CancellationToken cancellationToken);
    }
}
