// Nhà cung cấp AI kiểu OpenAI (OpenAI, DeepSeek, Groq, OpenRouter…): gọi API /chat/completions qua HTTP.
using System.Text.Json;
using Fin.Domain.Finance.Constants;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Model.Dto.Finance.Requests;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.External.Ai
{
    /// <summary>
    /// Gửi hội thoại tới mọi dịch vụ dùng chung kiểu API /chat/completions của OpenAI; đổi dịch vụ bằng ô BaseUrl và Model.
    /// Không gửi giới hạn số token vì mỗi dịch vụ đặt tên trường này khác nhau.
    /// </summary>
    public sealed class OpenAiProvider : IAiProvider
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptionsMonitor<AiOptions> _options;

        /// <summary>Nhận HttpClient factory và cấu hình AI.</summary>
        public OpenAiProvider(IHttpClientFactory httpClientFactory, IOptionsMonitor<AiOptions> options)
        {
            _httpClientFactory = httpClientFactory;
            _options = options;
        }

        /// <summary>Tên nhà cung cấp: "OpenAI".</summary>
        public string Name => AiProviders.OpenAI;

        /// <summary>Đã điền key, model và địa chỉ API (BaseUrl) chưa (đọc cấu hình hiện tại).</summary>
        public bool IsConfigured => _options.CurrentValue.OpenAI.IsConfigured && !string.IsNullOrWhiteSpace(_options.CurrentValue.OpenAI.BaseUrl);

        /// <summary>
        /// Luồng: gửi tới {BaseUrl}/chat/completions (key ở header Authorization: Bearer), lời dặn hệ thống là tin đầu vai
        /// "system" → dừng vì bộ lọc nội dung mà không có chữ thì báo từ chối → trả chữ của lựa chọn đầu tiên.
        /// </summary>
        public async Task<string> AskAsync(string system, IReadOnlyList<ChatMessageRequest> messages, CancellationToken cancellationToken)
        {
            var settings = _options.CurrentValue.OpenAI;
            var body = new
            {
                model = settings.Model.Trim(),
                messages = new[] { new { role = "system", content = system } }
                    .Concat(messages.Select(m => new { role = m.Role == ChatRoles.Assistant ? "assistant" : "user", content = m.Content })),
            };

            using var client = _httpClientFactory.CreateClient();
            using var doc = await AiHttp.PostJsonAsync(client, $"{settings.BaseUrl.Trim().TrimEnd('/')}/chat/completions",
                new Dictionary<string, string> { ["Authorization"] = $"Bearer {settings.ApiKey.Trim()}" }, body, cancellationToken);

            var text = string.Empty;
            var finishReason = string.Empty;
            if (doc.RootElement.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
            {
                var choice = choices[0];
                finishReason = choice.TryGetProperty("finish_reason", out var reason) && reason.ValueKind == JsonValueKind.String ? reason.GetString()! : string.Empty;
                if (choice.TryGetProperty("message", out var message) && message.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String)
                {
                    text = content.GetString()!.Trim();
                }
            }
            if (text.Length == 0)
            {
                throw new AiException(finishReason == "content_filter" ? "từ chối trả lời câu hỏi này." : "không có câu trả lời.");
            }
            return text;
        }
    }
}
