// Kiểm tra dữ liệu: hội thoại có 1–40 tin nhắn, đúng vai, không trống, không quá dài; tin đầu và tin cuối là của người dùng.
using FluentValidation;
using Fin.Domain.Finance.Constants;
using Fin.Service.Finance.UseCases.Chat.Commands;

namespace Fin.Service.Finance.UseCases.Chat.Validators
{
    /// <summary>
    /// Hội thoại có từ 1 đến ChatRoles.MaxMessages tin nhắn; mỗi tin có vai "user" hoặc "assistant", nội dung không trống
    /// và tối đa ChatRoles.MaxContentLength ký tự; tin đầu và tin cuối phải là của người dùng (Claude yêu cầu hội thoại mở
    /// đầu bằng người dùng, và tin cuối là câu hỏi cần trả lời).
    /// </summary>
    public sealed class AskChatValidator : AbstractValidator<AskChatCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public AskChatValidator()
        {
            RuleFor(x => x.Messages).NotEmpty().WithMessage("Chưa có câu hỏi.");
            RuleFor(x => x.Messages).Must(x => x.Count <= ChatRoles.MaxMessages)
                .WithMessage($"Hội thoại quá dài (tối đa {ChatRoles.MaxMessages} tin nhắn). Bắt đầu cuộc trò chuyện mới.");
            RuleFor(x => x.Messages).Must(x => x.Count == 0 || (x[0].Role?.Trim() == ChatRoles.User && x[^1].Role?.Trim() == ChatRoles.User))
                .WithMessage("Tin nhắn đầu và tin nhắn cuối phải là câu hỏi của người dùng.");
            RuleForEach(x => x.Messages).ChildRules(message =>
            {
                message.RuleFor(m => m.Role).Must(r => ChatRoles.IsValid(r?.Trim()))
                    .WithMessage("Vai của tin nhắn phải là \"user\" hoặc \"assistant\".");
                message.RuleFor(m => m.Content).Must(c => !string.IsNullOrWhiteSpace(c)).WithMessage("Tin nhắn không được để trống.");
                message.RuleFor(m => m.Content).Must(c => c is null || c.Trim().Length <= ChatRoles.MaxContentLength)
                    .WithMessage($"Mỗi tin nhắn tối đa {ChatRoles.MaxContentLength} ký tự.");
            });
        }
    }
}
