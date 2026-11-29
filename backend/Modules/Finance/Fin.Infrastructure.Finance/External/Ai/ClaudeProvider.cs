// Nhà cung cấp AI Claude: gọi Claude API bằng SDK Anthropic chính thức.
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Beta;
using Anthropic.Models.Beta.Messages;
using Fin.Domain.Finance.Constants;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Model.Dto.Finance.Requests;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.External.Ai
{
    /// <summary>
    /// Gửi hội thoại cho Claude. Bật "fallbacks" phía máy chủ: khi model chính từ chối một câu hỏi vì bộ lọc an toàn,
    /// Claude tự chuyển sang model dự phòng phù hợp trong cùng lượt gọi thay vì dừng hẳn.
    /// </summary>
    public sealed class ClaudeProvider : IAiProvider
    {
        private readonly IOptionsMonitor<AiOptions> _options;
        private readonly Lock _clientLock = new();
        private (string ApiKey, AnthropicClient Client)? _client;

        /// <summary>Nhận cấu hình AI (đọc lại mỗi lần gọi nên sửa file key là có hiệu lực ngay).</summary>
        public ClaudeProvider(IOptionsMonitor<AiOptions> options)
        {
            _options = options;
        }

        /// <summary>Tên nhà cung cấp: "Claude".</summary>
        public string Name => AiProviders.Claude;

        /// <summary>Đã điền key, model chưa (đọc cấu hình hiện tại).</summary>
        public bool IsConfigured => _options.CurrentValue.Claude.IsConfigured;

        /// <summary>
        /// Luồng: gửi lời dặn hệ thống và hội thoại → Claude từ chối thì báo → ghép các đoạn chữ của câu trả lời. Lỗi của API
        /// (key sai, hết credit, quá tải, mất mạng) đổi thành AiException với câu báo dễ hiểu.
        /// </summary>
        public async Task<string> AskAsync(string system, IReadOnlyList<ChatMessageRequest> messages, CancellationToken cancellationToken)
        {
            var settings = _options.CurrentValue.Claude;
            BetaMessage response;
            try
            {
                response = await GetClient(settings.ApiKey.Trim()).Beta.Messages.Create(new MessageCreateParams
                {
                    Model = settings.Model.Trim(),
                    MaxTokens = settings.MaxTokens,
                    Betas = [AnthropicBeta.ServerSideFallback2026_07_01],
                    Fallbacks = new Default(),
                    System = system,
                    Messages = messages.Select(ToParam).ToList(),
                }, cancellationToken);
            }
            catch (AnthropicUnauthorizedException e)
            {
                throw new AiException(AiHttp.Describe(401, e.Message), e);
            }
            catch (AnthropicRateLimitException e)
            {
                throw new AiException(AiHttp.Describe(429, e.Message), e);
            }
            catch (Anthropic5xxException e)
            {
                throw new AiException(AiHttp.Describe(500, e.Message), e);
            }
            catch (AnthropicApiException e)
            {
                throw new AiException(AiHttp.Describe(0, e.Message), e);
            }
            catch (HttpRequestException e)
            {
                throw new AiException("không kết nối được, kiểm tra mạng Internet.", e);
            }

            if (response.StopReason == "refusal")
            {
                throw new AiException("từ chối trả lời câu hỏi này.");
            }
            return string.Join("\n\n", response.Content.Select(b => b.Value).OfType<BetaTextBlock>().Select(t => t.Text)).Trim();
        }

        /// <summary>Đổi một tin nhắn của web thành tin nhắn gửi Claude theo đúng vai (người dùng / trợ lý).</summary>
        private static BetaMessageParam ToParam(ChatMessageRequest message) => message.Role == ChatRoles.Assistant
            ? new BetaAssistantMessageParam { Content = message.Content }
            : new BetaUserMessageParam { Content = message.Content };

        /// <summary>Dùng lại một client cho cùng key (để không mở kết nối mới mỗi câu hỏi); đổi key thì tạo client mới.</summary>
        private AnthropicClient GetClient(string apiKey)
        {
            lock (_clientLock)
            {
                if (_client is not { } current || current.ApiKey != apiKey)
                {
                    _client = (apiKey, new AnthropicClient { ApiKey = apiKey });
                }
                return _client.Value.Client;
            }
        }
    }
}
