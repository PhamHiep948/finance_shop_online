// Handler xử lý: gửi hội thoại cho AI kèm lời dặn hệ thống và trả về câu trả lời.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Chat.Commands.Handlers
{
    /// <summary>Handler MediatR: gửi hội thoại cho AI kèm lời dặn hệ thống và trả về câu trả lời.</summary>
    public sealed class AskChatHandler : IRequestHandler<AskChatCommand, Response<ChatResponse>>
    {
        private readonly IAiChatClient _ai;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public AskChatHandler(IAiChatClient ai)
        {
            _ai = ai;
        }

        /// <summary>
        /// Bỏ khoảng trắng thừa hai đầu mỗi tin nhắn rồi gửi cả hội thoại cho AI (nhà cung cấp nào trả lời được), trả về
        /// câu trả lời kèm tên nhà cung cấp. Không đọc hay ghi database. Lỗi của AI (chưa có key, key sai, hết credit…) để
        /// AiException đi ra middleware báo lỗi 400 cho người dùng.
        /// </summary>
        public async Task<Response<ChatResponse>> Handle(AskChatCommand request, CancellationToken cancellationToken)
        {
            var messages = request.Messages
                .Select(m => new ChatMessageRequest { Role = m.Role.Trim(), Content = m.Content.Trim() })
                .ToList();
            return Response<ChatResponse>.Ok(await _ai.AskAsync(ChatPrompts.System, messages, cancellationToken));
        }
    }
}
