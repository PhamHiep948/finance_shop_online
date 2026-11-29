// Trợ lý hỏi đáp gọi AI: chọn nhà cung cấp đã cấu hình theo thứ tự, lỗi thì chuyển nhà khác.
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Gửi hội thoại cho AI và nhận câu trả lời kèm tên nhà cung cấp đã trả lời (tách giao diện để test thay bản giả).</summary>
    public interface IAiChatClient
    {
        /// <summary>
        /// Thử lần lượt các nhà cung cấp đã cấu hình; trả về câu trả lời của nhà đầu tiên trả lời được. Không nhà nào cấu hình
        /// hoặc tất cả đều lỗi thì báo AiException kèm lý do của từng nhà.
        /// </summary>
        Task<ChatResponse> AskAsync(string system, IReadOnlyList<ChatMessageRequest> messages, CancellationToken cancellationToken);
    }
}
