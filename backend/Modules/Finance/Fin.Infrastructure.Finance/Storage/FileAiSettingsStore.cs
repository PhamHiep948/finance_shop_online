// Lưu cài đặt AI (key, model, thứ tự thử) vào file ai.settings.json ở thư mục chạy của API: file mà Program.cs nạp làm cấu hình.
using System.Text.Json;
using System.Text.Json.Nodes;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.Storage
{
    /// <summary>
    /// Đọc / ghi ai.settings.json. Đọc thẳng từ file (không qua cấu hình đang dùng) vì cấu hình chỉ nạp lại sau khi file đổi
    /// một lúc, lưu hai lần liền nhau mà đọc từ cấu hình thì lần sau có thể ghi đè key vừa lưu bằng key cũ.
    /// </summary>
    public sealed class FileAiSettingsStore : IAiSettingsStore
    {
        private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };
        private static readonly JsonDocumentOptions ParseOptions = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        private static readonly JsonNodeOptions NodeOptions = new() { PropertyNameCaseInsensitive = true };

        private readonly IOptionsMonitor<AiOptions> _options;
        private readonly string _path;
        private readonly Lock _gate = new();

        /// <summary>Nhận cấu hình AI đang dùng và thư mục chạy của API (nơi đặt ai.settings.json).</summary>
        public FileAiSettingsStore(IHostEnvironment environment, IOptionsMonitor<AiOptions> options)
        {
            _options = options;
            _path = Path.Combine(environment.ContentRootPath, AiOptions.FileName);
        }

        /// <summary>
        /// Chưa có file thì chép cấu hình đang dùng (có thể nằm ở appsettings.json). Có file thì đọc mục "Ai" của file theo
        /// đúng cách app đọc cấu hình (cho phép chú thích, giữ giá trị mặc định cho ô không ghi). File sai định dạng thì báo lỗi.
        /// </summary>
        public AiOptions Read()
        {
            lock (_gate)
            {
                if (!File.Exists(_path))
                {
                    var current = _options.CurrentValue;
                    return new AiOptions
                    {
                        Order = [.. current.Order],
                        Claude = current.Claude.Copy(),
                        Gemini = current.Gemini.Copy(),
                        OpenAI = current.OpenAI.Copy(),
                    };
                }
                try
                {
                    using var stream = new MemoryStream(File.ReadAllBytes(_path));
                    var settings = new AiOptions();
                    new ConfigurationBuilder().AddJsonStream(stream).Build().GetSection(AiOptions.SectionName).Bind(settings);
                    return settings;
                }
                catch (Exception e) when (e is FormatException or InvalidDataException or JsonException)
                {
                    throw new AiException($"File {AiOptions.FileName} bị sai định dạng: sửa lại cho đúng hoặc xóa file rồi nhập key lại trên trang.", e);
                }
            }
        }

        /// <summary>
        /// Luồng: đọc file cũ (nếu có) → ghi đè thứ tự thử và ApiKey / Model / BaseUrl của từng nhà, giữ nguyên các mục khác
        /// (ví dụ MaxTokens) → ghi ra file tạm rồi đổi tên thành ai.settings.json, để app đang theo dõi file không bao giờ đọc
        /// phải file ghi dở. Ô BaseUrl trống thì bỏ khỏi file để dùng địa chỉ mặc định. Chú thích trong file cũ không giữ lại.
        /// </summary>
        public void Save(AiOptions settings)
        {
            lock (_gate)
            {
                JsonObject root;
                try
                {
                    root = File.Exists(_path)
                        ? JsonNode.Parse(File.ReadAllText(_path), NodeOptions, ParseOptions) as JsonObject ?? new JsonObject(NodeOptions)
                        : new JsonObject(NodeOptions);
                }
                catch (JsonException e)
                {
                    throw new AiException($"File {AiOptions.FileName} bị sai định dạng: sửa lại cho đúng hoặc xóa file rồi nhập key lại trên trang.", e);
                }

                if (root[AiOptions.SectionName] is not JsonObject ai)
                {
                    ai = new JsonObject(NodeOptions);
                    root[AiOptions.SectionName] = ai;
                }
                ai["Order"] = new JsonArray([.. settings.Order.Select(n => JsonValue.Create(n))]);
                foreach (var name in AiProviders.DefaultOrder)
                {
                    var provider = settings.Provider(name)!;
                    if (ai[name] is not JsonObject node)
                    {
                        node = new JsonObject(NodeOptions);
                        ai[name] = node;
                    }
                    node["ApiKey"] = provider.ApiKey;
                    node["Model"] = provider.Model;
                    if (string.IsNullOrWhiteSpace(provider.BaseUrl))
                    {
                        node.Remove("BaseUrl");
                    }
                    else
                    {
                        node["BaseUrl"] = provider.BaseUrl;
                    }
                }

                var temp = _path + ".tmp";
                File.WriteAllText(temp, root.ToJsonString(WriteOptions));
                File.Move(temp, _path, overwrite: true);
            }
        }
    }
}
