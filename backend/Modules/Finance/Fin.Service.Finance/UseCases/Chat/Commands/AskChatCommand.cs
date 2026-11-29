// Yêu cầu trợ lý hỏi đáp trả lời câu hỏi mới nhất trong hội thoại.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Chat.Commands
{
    /// <summary>Gửi toàn bộ hội thoại (tin cuối là câu hỏi mới của người dùng) để trợ lý trả lời.</summary>
    public sealed class AskChatCommand : IRequest<Response<ChatResponse>>
    {
        public List<ChatMessageRequest> Messages { get; set; } = [];
    }
}
