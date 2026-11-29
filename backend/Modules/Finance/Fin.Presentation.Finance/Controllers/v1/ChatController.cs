// API /api/v1/chat: trợ lý hỏi đáp (Claude) trả lời câu hỏi của người dùng.
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.Chat.Commands;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Trợ lý hỏi đáp (Claude).</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/chat")]
    public sealed class ChatController : BaseApiController
    {
        /// <summary>POST: gửi hội thoại (tin cuối là câu hỏi mới), nhận câu trả lời của trợ lý.</summary>
        [HttpPost]
        public async Task<IActionResult> AskAsync(ChatRequest request) =>
            Ok(await Mediator.Send(new AskChatCommand { Messages = request.Messages }));
    }
}
