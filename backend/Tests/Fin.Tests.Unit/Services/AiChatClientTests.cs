// Test gọi AI của trợ lý hỏi đáp: chọn / chuyển nhà cung cấp, gọi Gemini và OpenAI qua máy chủ giả, câu báo lỗi.
using System.Net;
using System.Text.Json;
using Fin.Domain.Finance.Constants;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.External.Ai;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Model.Dto.Finance.Requests;
using Fin.Tests.Unit.Support;

namespace Fin.Tests.Unit.Services
{
    /// <summary>Kiểm tra AiChatClient (thứ tự, bỏ qua nhà chưa có key, chuyển nhà khi lỗi), GeminiProvider, OpenAiProvider và AiHttp.</summary>
    public sealed class AiChatClientTests
    {
        private static readonly ChatMessageRequest[] Question = [new() { Role = ChatRoles.User, Content = "Chào" }];

        /// <summary>Nhà cung cấp giả: có / chưa cấu hình, trả câu cố định hoặc báo lỗi; ghi lại đã bị gọi chưa.</summary>
        private sealed class FakeProvider(string name, bool configured, string? reply, string? error = null) : IAiProvider
        {
            public bool Called { get; private set; }

            /// <summary>Tên nhà cung cấp giả.</summary>
            public string Name => name;

            /// <summary>Có cấu hình hay không (cố định khi tạo).</summary>
            public bool IsConfigured => configured;

            /// <summary>Ghi lại đã gọi; có lỗi thì báo AiException, không thì trả câu cố định.</summary>
            public Task<string> AskAsync(string system, IReadOnlyList<ChatMessageRequest> messages, CancellationToken cancellationToken)
            {
                Called = true;
                return error is null ? Task.FromResult(reply!) : throw new AiException(error);
            }
        }

        /// <summary>Tạo AiChatClient với các nhà cung cấp giả và thứ tự `order`.</summary>
        private static AiChatClient Client(string[] order, params IAiProvider[] providers) =>
            new(providers, new StaticOptionsMonitor<AiOptions>(new AiOptions { Order = order }));

        /// <summary>Chưa nhà nào có key thì báo cần nhập key ở phần Cài đặt AI.</summary>
        [Fact]
        public async Task No_configured_provider_asks_for_a_key()
        {
            var client = Client([], new FakeProvider("Claude", false, "x"), new FakeProvider("Gemini", false, "y"));
            var error = await Assert.ThrowsAsync<AiException>(() => client.AskAsync("dặn", Question, CancellationToken.None));
            Assert.Contains("Cài đặt AI", error.Message);
        }

        /// <summary>Bỏ qua nhà chưa có key, dùng nhà đầu tiên đã cấu hình theo thứ tự mặc định; trả kèm tên nhà.</summary>
        [Fact]
        public async Task Skips_unconfigured_providers_in_default_order()
        {
            var claude = new FakeProvider("Claude", false, "từ Claude");
            var gemini = new FakeProvider("Gemini", true, "từ Gemini");
            var result = await Client([], gemini, claude).AskAsync("dặn", Question, CancellationToken.None);

            Assert.Equal("từ Gemini", result.Reply);
            Assert.Equal("Gemini", result.Provider);
            Assert.False(claude.Called);
        }

        /// <summary>Thứ tự trong cấu hình được tôn trọng (không phân biệt hoa thường), tên lạ bị bỏ qua.</summary>
        [Fact]
        public async Task Respects_configured_order()
        {
            var claude = new FakeProvider("Claude", true, "từ Claude");
            var gemini = new FakeProvider("Gemini", true, "từ Gemini");
            var result = await Client(["khong-co", "gemini", "Claude"], claude, gemini).AskAsync("dặn", Question, CancellationToken.None);

            Assert.Equal("Gemini", result.Provider);
            Assert.False(claude.Called);
        }

        /// <summary>Nhà đầu tiên lỗi (ví dụ hết credit) thì tự chuyển sang nhà sau.</summary>
        [Fact]
        public async Task Falls_back_to_next_provider_on_error()
        {
            var claude = new FakeProvider("Claude", true, null, "tài khoản đã hết credit.");
            var gemini = new FakeProvider("Gemini", true, "từ Gemini");
            var result = await Client([], claude, gemini).AskAsync("dặn", Question, CancellationToken.None);

            Assert.True(claude.Called);
            Assert.Equal("Gemini", result.Provider);
        }

        /// <summary>Tất cả đều lỗi thì báo lý do của từng nhà kèm tên; chỉ một nhà thì báo gọn lý do của nhà đó.</summary>
        [Fact]
        public async Task Reports_every_failure_when_all_providers_fail()
        {
            var all = Client([], new FakeProvider("Claude", true, null, "hết credit A."), new FakeProvider("Gemini", true, null, "hết credit B."));
            var error = await Assert.ThrowsAsync<AiException>(() => all.AskAsync("dặn", Question, CancellationToken.None));
            Assert.Equal("Không AI nào trả lời được. Claude: hết credit A. Gemini: hết credit B.", error.Message);

            var one = Client([], new FakeProvider("Gemini", true, null, "hết credit B."));
            error = await Assert.ThrowsAsync<AiException>(() => one.AskAsync("dặn", Question, CancellationToken.None));
            Assert.Equal("Gemini: hết credit B.", error.Message);
        }

        /// <summary>Đọc nội dung request ngay lúc máy chủ giả nhận (request bị hủy sau khi gửi xong nên không đọc lại được).</summary>
        private static string ReadBody(HttpRequestMessage request)
        {
            using var reader = new StreamReader(request.Content!.ReadAsStream());
            return reader.ReadToEnd();
        }

        /// <summary>Cấu hình có Gemini với key và model cho test.</summary>
        private static StaticOptionsMonitor<AiOptions> GeminiOptions() =>
            new(new AiOptions { Gemini = new AiProviderOptions { ApiKey = "g-key", Model = "gemini-flash-latest", MaxTokens = 500 } });

        /// <summary>
        /// Gemini: gửi key ở header, lời dặn vào systemInstruction, câu trả lời trước của trợ lý có vai "model"; ghép chữ
        /// trả lời và bỏ phần "suy nghĩ".
        /// </summary>
        [Fact]
        public async Task Gemini_sends_conversation_and_reads_reply()
        {
            var sent = string.Empty;
            var http = new FakeHttpHandler().On(url => url.Contains("models/gemini-flash-latest:generateContent", StringComparison.Ordinal), req =>
            {
                sent = ReadBody(req);
                return (HttpStatusCode.OK, """{"candidates":[{"content":{"parts":[{"text":"nghĩ thầm","thought":true},{"text":"Xin "},{"text":"chào!"}]},"finishReason":"STOP"}]}""");
            });
            var provider = new GeminiProvider(new FakeHttpClientFactory(http), GeminiOptions());
            ChatMessageRequest[] conversation =
            [
                new() { Role = ChatRoles.User, Content = "Hỏi 1" },
                new() { Role = ChatRoles.Assistant, Content = "Đáp 1" },
                new() { Role = ChatRoles.User, Content = "Hỏi 2" },
            ];

            Assert.Equal("Xin chào!", await provider.AskAsync("dặn", conversation, CancellationToken.None));
            var request = Assert.Single(http.Requests);
            Assert.Equal("g-key", request.Headers.GetValues("x-goog-api-key").Single());
            using var body = JsonDocument.Parse(sent);
            Assert.Equal("dặn", body.RootElement.GetProperty("systemInstruction").GetProperty("parts")[0].GetProperty("text").GetString());
            Assert.Equal(["user", "model", "user"], body.RootElement.GetProperty("contents").EnumerateArray().Select(c => c.GetProperty("role").GetString()));
            Assert.Equal(500, body.RootElement.GetProperty("generationConfig").GetProperty("maxOutputTokens").GetInt32());
        }

        /// <summary>Gemini hết credit (402) và câu hỏi bị chặn: báo câu dễ hiểu.</summary>
        [Fact]
        public async Task Gemini_errors_are_described()
        {
            var http = new FakeHttpHandler().On("generateContent",
                """{"error":{"code":402,"message":"Your prepayment credits are depleted.","status":"RESOURCE_EXHAUSTED"}}""", HttpStatusCode.PaymentRequired);
            var provider = new GeminiProvider(new FakeHttpClientFactory(http), GeminiOptions());
            var error = await Assert.ThrowsAsync<AiException>(() => provider.AskAsync("dặn", Question, CancellationToken.None));
            Assert.Contains("hết credit", error.Message);

            http.On("generateContent", """{"promptFeedback":{"blockReason":"SAFETY"}}""");
            error = await Assert.ThrowsAsync<AiException>(() => provider.AskAsync("dặn", Question, CancellationToken.None));
            Assert.Contains("từ chối", error.Message);
        }

        /// <summary>OpenAI-compatible: gửi tới {BaseUrl}/chat/completions với Bearer key, lời dặn là tin "system" đầu tiên.</summary>
        [Fact]
        public async Task OpenAi_compatible_sends_to_base_url_and_reads_reply()
        {
            var sent = string.Empty;
            var http = new FakeHttpHandler().On(url => url == "https://api.deepseek.com/v1/chat/completions", req =>
            {
                sent = ReadBody(req);
                return (HttpStatusCode.OK, """{"choices":[{"message":{"role":"assistant","content":" Chào bạn! "},"finish_reason":"stop"}]}""");
            });
            var options = new StaticOptionsMonitor<AiOptions>(new AiOptions
            {
                OpenAI = new AiProviderOptions { ApiKey = "o-key", Model = "deepseek-chat", BaseUrl = "https://api.deepseek.com/v1/" },
            });
            var provider = new OpenAiProvider(new FakeHttpClientFactory(http), options);

            Assert.True(provider.IsConfigured);
            Assert.Equal("Chào bạn!", await provider.AskAsync("dặn", Question, CancellationToken.None));
            var request = Assert.Single(http.Requests);
            Assert.Equal("Bearer o-key", request.Headers.GetValues("Authorization").Single());
            using var body = JsonDocument.Parse(sent);
            Assert.Equal("deepseek-chat", body.RootElement.GetProperty("model").GetString());
            Assert.Equal(["system", "user"], body.RootElement.GetProperty("messages").EnumerateArray().Select(m => m.GetProperty("role").GetString()));
        }

        /// <summary>OpenAI-compatible thiếu model thì coi như chưa cấu hình (tên model mỗi dịch vụ một khác, không đoán).</summary>
        [Fact]
        public void OpenAi_without_model_is_not_configured()
        {
            var provider = new OpenAiProvider(new FakeHttpClientFactory(new FakeHttpHandler()),
                new StaticOptionsMonitor<AiOptions>(new AiOptions { OpenAI = new AiProviderOptions { ApiKey = "o-key", BaseUrl = "https://api.openai.com/v1" } }));
            Assert.False(provider.IsConfigured);
        }

        /// <summary>Câu báo lỗi: hết credit (theo mã 402 hoặc theo chữ của Claude / OpenAI), key sai, model sai, quá tải, lỗi khác.</summary>
        [Fact]
        public void Describe_turns_api_errors_into_plain_words()
        {
            const string claudeCredit = "Status Code: BadRequest\n{\"type\":\"error\",\"error\":{\"type\":\"invalid_request_error\",\"message\":\"Your credit balance is too low to access the Anthropic API.\"}}";
            Assert.Contains("hết credit", AiHttp.Describe(0, claudeCredit));
            Assert.Contains("hết credit", AiHttp.Describe(429, """{"error":{"message":"You exceeded your current quota.","type":"insufficient_quota","code":"insufficient_quota"}}"""));
            Assert.Contains("hết credit", AiHttp.Describe(402, "{}"));
            Assert.Contains("API key không đúng", AiHttp.Describe(400, """{"error":{"code":400,"message":"API key not valid. Please pass a valid API key."}}"""));
            Assert.Contains("API key không đúng", AiHttp.Describe(401, "{}"));
            Assert.Contains("Model", AiHttp.Describe(404, "{}"));
            Assert.Contains("thử lại sau", AiHttp.Describe(429, """{"error":{"message":"Rate limit reached"}}"""));
            Assert.Contains("quá tải", AiHttp.Describe(503, "Service Unavailable"));
            Assert.Equal("lỗi 400: model: not found", AiHttp.Describe(400, """{"error":{"message":"model: not found"}}"""));
        }
    }
}
