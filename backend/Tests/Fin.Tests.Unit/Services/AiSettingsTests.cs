// Test cài đặt AI trên trang web: lưu / đọc file ai.settings.json, giữ key cũ khi bỏ trống, che key, kiểm tra dữ liệu.
using System.Text.Json;
using System.Text.Json.Nodes;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Finance.Storage;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.UseCases.AiSettings;
using Fin.Service.Finance.UseCases.AiSettings.Commands;
using Fin.Service.Finance.UseCases.AiSettings.Commands.Handlers;
using Fin.Service.Finance.UseCases.AiSettings.Validators;
using Fin.Tests.Unit.Support;

namespace Fin.Tests.Unit.Services
{
    /// <summary>Kiểm tra FileAiSettingsStore, UpdateAiSettingsHandler, AiSettingsMapper và UpdateAiSettingsValidator.</summary>
    public sealed class AiSettingsTests : IDisposable
    {
        private readonly TempHostEnvironment _environment = new();

        /// <summary>Xóa thư mục tạm của test.</summary>
        public void Dispose() => _environment.Dispose();

        /// <summary>Đường dẫn file ai.settings.json trong thư mục tạm.</summary>
        private string FilePath => Path.Combine(_environment.ContentRootPath, AiOptions.FileName);

        /// <summary>Tạo store đọc / ghi file trong thư mục tạm; `current` là cấu hình đang dùng khi chưa có file.</summary>
        private FileAiSettingsStore Store(AiOptions? current = null) =>
            new(_environment, new StaticOptionsMonitor<AiOptions>(current ?? new AiOptions()));

        /// <summary>Lưu cài đặt qua handler (giống trang web gọi PUT).</summary>
        private static Task<Response<AiSettingsResponse>> Update(FileAiSettingsStore store, List<string> order, params AiProviderSettingRequest[] providers) =>
            new UpdateAiSettingsHandler(store).Handle(new UpdateAiSettingsCommand { Order = order, Providers = [.. providers] }, CancellationToken.None);

        /// <summary>Chưa có file thì đọc cấu hình đang dùng; sửa bản đọc ra không làm đổi cấu hình đang dùng.</summary>
        [Fact]
        public void Read_without_file_copies_current_options()
        {
            var current = new AiOptions { Order = ["Gemini"], Gemini = new AiProviderOptions { ApiKey = "g-key", Model = "gemini-x" } };
            var settings = Store(current).Read();
            settings.Gemini.ApiKey = "changed";

            Assert.Equal(["Gemini"], settings.Order);
            Assert.Equal("g-key", current.Gemini.ApiKey);
            Assert.Equal("claude-opus-5-5", settings.Claude.Model);
        }

        /// <summary>
        /// Lưu key mới thì ghi vào file và đọc lại được ngay; lần lưu sau bỏ trống ô key thì giữ key cũ; các mục khác trong
        /// file (MaxTokens, chú thích, mục ngoài "Ai") vẫn đọc được và được giữ lại.
        /// </summary>
        [Fact]
        public async Task Save_keeps_old_key_when_blank_and_preserves_other_fields()
        {
            File.WriteAllText(FilePath, """
                {
                  // chú thích của người dùng
                  "Ai": { "Claude": { "ApiKey": "", "Model": "claude-opus-5-5", "MaxTokens": 2000 } },
                  "Other": 1
                }
                """);
            var store = Store();

            await Update(store, [], new AiProviderSettingRequest { Name = "claude", ApiKey = "  sk-ant-api03-abcdefgh1234  " });
            await Update(store, ["Gemini", "Claude"], new AiProviderSettingRequest { Name = "Claude", ApiKey = "" },
                new AiProviderSettingRequest { Name = "Gemini", ApiKey = "AQ.gemini-key-9876", Model = " gemini-flash-latest " });

            var saved = store.Read();
            Assert.Equal("sk-ant-api03-abcdefgh1234", saved.Claude.ApiKey);
            Assert.Equal(2000, saved.Claude.MaxTokens);
            Assert.Equal("AQ.gemini-key-9876", saved.Gemini.ApiKey);
            Assert.Equal("gemini-flash-latest", saved.Gemini.Model);
            Assert.Equal(["Gemini", "Claude", "OpenAI"], saved.Order);
            Assert.Equal(1, (int)JsonNode.Parse(File.ReadAllText(FilePath))!["Other"]!);
            Assert.False(File.Exists(FilePath + ".tmp"));
        }

        /// <summary>Chọn xóa key thì key bị xóa; địa chỉ API của OpenAI lưu được, dấu "/" cuối bị bỏ.</summary>
        [Fact]
        public async Task Save_clears_key_and_sets_base_url()
        {
            var store = Store();
            await Update(store, [], new AiProviderSettingRequest { Name = "OpenAI", ApiKey = "sk-openai-1234567", Model = "gpt-x", BaseUrl = "https://api.deepseek.com/v1/" });
            await Update(store, [], new AiProviderSettingRequest { Name = "OpenAI", ApiKey = "sk-ignored", ClearKey = true });

            var saved = store.Read();
            Assert.Equal(string.Empty, saved.OpenAI.ApiKey);
            Assert.Equal("gpt-x", saved.OpenAI.Model);
            Assert.Equal("https://api.deepseek.com/v1", saved.OpenAI.BaseUrl);
        }

        /// <summary>Kết quả trả về trang web không bao giờ có nguyên key, chỉ còn 4 ký tự cuối.</summary>
        [Fact]
        public async Task Response_never_contains_the_full_key()
        {
            var result = await Update(Store(), [], new AiProviderSettingRequest { Name = "Claude", ApiKey = "sk-ant-api03-secret-WXYZ" });

            var claude = Assert.Single(result.Data!.Providers, p => p.Name == "Claude");
            Assert.True(claude.HasKey);
            Assert.Equal("••••WXYZ", claude.KeyHint);
            Assert.DoesNotContain("secret", JsonSerializer.Serialize(result));
            Assert.Equal(["Claude", "Gemini", "OpenAI"], result.Data.Providers.Select(p => p.Name));
        }

        /// <summary>Che key: rỗng thì rỗng, key ngắn thì che hết, key dài thì còn 4 ký tự cuối.</summary>
        [Fact]
        public void MaskKey_hides_all_but_last_four()
        {
            Assert.Equal(string.Empty, AiSettingsMapper.MaskKey(""));
            Assert.Equal("••••", AiSettingsMapper.MaskKey("12345678"));
            Assert.Equal("••••6789", AiSettingsMapper.MaskKey("123456789"));
        }

        /// <summary>File sai định dạng thì báo lỗi dễ hiểu thay vì ghi đè mất nội dung.</summary>
        [Fact]
        public void Broken_file_reports_error()
        {
            File.WriteAllText(FilePath, "{ \"Ai\": { ");
            var error = Assert.Throws<AiException>(() => Store().Read());
            Assert.Contains("sai định dạng", error.Message);
        }

        /// <summary>Từ chối: tên nhà lạ, key có khoảng trắng, địa chỉ API không phải http(s); chấp nhận dữ liệu bình thường.</summary>
        [Fact]
        public void Validator_rejects_bad_input()
        {
            static bool IsValid(List<string> order, params AiProviderSettingRequest[] providers) =>
                new UpdateAiSettingsValidator().Validate(new UpdateAiSettingsCommand { Order = order, Providers = [.. providers] }).IsValid;

            Assert.True(IsValid(["Gemini"], new AiProviderSettingRequest { Name = "OpenAI", ApiKey = "sk-1", Model = "gpt", BaseUrl = "https://openrouter.ai/api/v1" }));
            Assert.True(IsValid([], new AiProviderSettingRequest { Name = "Claude", ApiKey = "  sk-ant  " }));
            Assert.False(IsValid(["Mistral"]));
            Assert.False(IsValid([], new AiProviderSettingRequest { Name = "Mistral", ApiKey = "x" }));
            Assert.False(IsValid([], new AiProviderSettingRequest { Name = "Claude", ApiKey = "sk-ant\nabc" }));
            Assert.False(IsValid([], new AiProviderSettingRequest { Name = "OpenAI", BaseUrl = "file:///C:/x" }));
            Assert.False(IsValid([], new AiProviderSettingRequest { Name = "OpenAI", BaseUrl = "api.openai.com" }));
        }
    }
}
