// Nhà cung cấp AI Gemini (Google): gọi API generateContent của Gemini qua HTTP.
using System.Text.Json;
using Fin.Domain.Finance.Constants;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Model.Dto.Finance.Requests;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.External.Ai
{
    /// <summary>Gửi hội thoại cho Gemini: lời dặn hệ thống đi vào systemInstruction, câu trả lời trước của trợ lý có vai "model".</summary>
    public sealed class GeminiProvider : IAiProvider
    {
        /// <summary>Địa chỉ API Gemini mặc định khi ô BaseUrl bỏ trống.</summary>
        public const string DefaultBaseUrl = "https://generativelanguage.googleapis.com/v1beta";

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptionsMonitor<AiOptions> _options;

        /// <summary>Nhận HttpClient factory và cấu hình AI.</summary>
        public GeminiProvider(IHttpClientFactory httpClientFactory, IOptionsMonitor<AiOptions> options)
        {
            _httpClientFactory = httpClientFactory;
            _options = options;
        }

        /// <summary>Tên nhà cung cấp: "Gemini".</summary>
        public string Name => AiProviders.Gemini;

        /// <summary>Đã điền key, model chưa (đọc cấu hình hiện tại).</summary>
        public bool IsConfigured => _options.CurrentValue.Gemini.IsConfigured;

        /// <summary>
        /// Luồng: gửi tới {BaseUrl}/models/{Model}:generateContent (key ở header x-goog-api-key) → Gemini chặn câu hỏi
        /// (promptFeedback.blockReason) hoặc dừng vì an toàn mà không có chữ thì báo từ chối → ghép chữ các phần trả lời,
        /// bỏ phần "suy nghĩ" (thought) của model.
        /// </summary>
        public async Task<string> AskAsync(string system, IReadOnlyList<ChatMessageRequest> messages, CancellationToken cancellationToken)
        {
            var settings = _options.CurrentValue.Gemini;
            var baseUrl = string.IsNullOrWhiteSpace(settings.BaseUrl) ? DefaultBaseUrl : settings.BaseUrl.Trim().TrimEnd('/');
            var body = new
            {
                systemInstruction = new { parts = new[] { new { text = system } } },
                contents = messages.Select(m => new
                {
                    role = m.Role == ChatRoles.Assistant ? "model" : "user",
                    parts = new[] { new { text = m.Content } },
                }),
                generationConfig = new { maxOutputTokens = settings.MaxTokens },
            };

            using var client = _httpClientFactory.CreateClient();
            using var doc = await AiHttp.PostJsonAsync(client, $"{baseUrl}/models/{Uri.EscapeDataString(settings.Model.Trim())}:generateContent",
                new Dictionary<string, string> { ["x-goog-api-key"] = settings.ApiKey.Trim() }, body, cancellationToken);
            var root = doc.RootElement;
            if (root.TryGetProperty("promptFeedback", out var feedback) && feedback.TryGetProperty("blockReason", out _))
            {
                throw new AiException("từ chối trả lời câu hỏi này.");
            }

            var text = string.Empty;
            var finishReason = string.Empty;
            if (root.TryGetProperty("candidates", out var candidates) && candidates.ValueKind == JsonValueKind.Array && candidates.GetArrayLength() > 0)
            {
                var candidate = candidates[0];
                finishReason = candidate.TryGetProperty("finishReason", out var reason) ? reason.GetString() ?? string.Empty : string.Empty;
                if (candidate.TryGetProperty("content", out var content) && content.TryGetProperty("parts", out var parts) && parts.ValueKind == JsonValueKind.Array)
                {
                    text = string.Concat(parts.EnumerateArray()
                        .Where(p => !(p.TryGetProperty("thought", out var thought) && thought.ValueKind == JsonValueKind.True))
                        .Select(p => p.TryGetProperty("text", out var t) ? t.GetString() : null)).Trim();
                }
            }
            if (text.Length == 0)
            {
                throw new AiException(finishReason is "SAFETY" or "PROHIBITED_CONTENT" or "BLOCKLIST" or "SPII"
                    ? "từ chối trả lời câu hỏi này."
                    : "không có câu trả lời.");
            }
            return text;
        }
    }
}
