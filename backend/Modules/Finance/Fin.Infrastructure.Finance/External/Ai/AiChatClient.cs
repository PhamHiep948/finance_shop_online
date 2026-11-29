// Trợ lý hỏi đáp gọi AI: thử lần lượt các nhà cung cấp đã cấu hình (Claude, Gemini, OpenAI…), nhà nào lỗi thì chuyển nhà sau.
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.External.Ai
{
    /// <summary>
    /// Chọn nhà cung cấp AI theo `Ai:Order` (bỏ trống = Claude → Gemini → OpenAI), bỏ qua nhà chưa điền key; nhà đang thử
    /// lỗi (hết credit, key sai, quá tải, mất mạng…) thì thử nhà tiếp theo, để chỉ cần một nhà còn dùng được là có câu trả lời.
    /// </summary>
    public sealed class AiChatClient : IAiChatClient
    {
        private readonly IReadOnlyList<IAiProvider> _providers;
        private readonly IOptionsMonitor<AiOptions> _options;

        /// <summary>Nhận mọi nhà cung cấp đã đăng ký và cấu hình AI.</summary>
        public AiChatClient(IEnumerable<IAiProvider> providers, IOptionsMonitor<AiOptions> options)
        {
            _providers = providers.ToList();
            _options = options;
        }

        /// <summary>
        /// Luồng: lấy các nhà đã cấu hình theo thứ tự (tên lạ hoặc trùng thì bỏ) → không có nhà nào thì báo cần điền key → thử
        /// từng nhà, nhà đầu tiên trả lời được thì trả về kèm tên nhà → tất cả lỗi thì báo lý do của từng nhà.
        /// </summary>
        public async Task<ChatResponse> AskAsync(string system, IReadOnlyList<ChatMessageRequest> messages, CancellationToken cancellationToken)
        {
            var order = _options.CurrentValue.Order.Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
            var candidates = (order.Count > 0 ? order : [.. AiProviders.DefaultOrder])
                .Select(name => _providers.FirstOrDefault(p => string.Equals(p.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
                .OfType<IAiProvider>()
                .Distinct()
                .Where(p => p.IsConfigured)
                .ToList();
            if (candidates.Count == 0)
            {
                throw new AiException("Chưa cấu hình AI: bấm nút Cài đặt AI (bánh răng) trong khung trợ lý rồi nhập API key của Claude, Gemini hoặc OpenAI.");
            }

            var errors = new List<string>();
            foreach (var provider in candidates)
            {
                try
                {
                    var reply = await provider.AskAsync(system, messages, cancellationToken);
                    return new ChatResponse { Reply = reply, Provider = provider.Name };
                }
                catch (AiException e)
                {
                    errors.Add($"{provider.Name}: {e.Message}");
                }
            }
            throw new AiException(errors.Count == 1 ? errors[0] : $"Không AI nào trả lời được. {string.Join(" ", errors)}");
        }
    }
}
