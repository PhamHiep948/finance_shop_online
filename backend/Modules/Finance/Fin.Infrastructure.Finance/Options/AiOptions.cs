// Cấu hình trợ lý hỏi đáp (mục "Ai" trong appsettings / ai.settings.json): key và model của từng nhà cung cấp AI.
namespace Fin.Infrastructure.Finance.Options
{
    /// <summary>
    /// Thứ tự thử các nhà cung cấp AI (`Order`, bỏ trống = Claude → Gemini → OpenAI) và cấu hình của từng nhà. Nhà nào chưa
    /// điền key (hoặc model) thì bỏ qua; nhà đang thử bị lỗi thì tự chuyển sang nhà tiếp theo.
    /// </summary>
    public sealed class AiOptions
    {
        public const string SectionName = "Ai";

        /// <summary>File riêng chứa cài đặt AI (nằm cạnh appsettings.json, không đưa lên git), Program.cs nạp làm cấu hình.</summary>
        public const string FileName = "ai.settings.json";

        public string[] Order { get; set; } = [];
        public AiProviderOptions Claude { get; set; } = new() { Model = "claude-opus-5-5" };
        public AiProviderOptions Gemini { get; set; } = new() { Model = "gemini-flash-latest" };
        public AiProviderOptions OpenAI { get; set; } = new() { BaseUrl = "https://api.openai.com/v1" };

        /// <summary>Cấu hình của nhà cung cấp tên `name` (không phân biệt hoa thường); tên lạ thì null.</summary>
        public AiProviderOptions? Provider(string name) => name.Trim().ToUpperInvariant() switch
        {
            "CLAUDE" => Claude,
            "GEMINI" => Gemini,
            "OPENAI" => OpenAI,
            _ => null,
        };
    }

    /// <summary>
    /// Cấu hình một nhà cung cấp AI: API key, tên model, địa chỉ API (chỉ cần cho OpenAI-compatible, ví dụ DeepSeek, Groq,
    /// OpenRouter) và số token tối đa của một câu trả lời.
    /// </summary>
    public sealed class AiProviderOptions
    {
        public string ApiKey { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = string.Empty;
        public int MaxTokens { get; set; } = 16000;

        /// <summary>Đã đủ key và model để gọi chưa.</summary>
        public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey) && !string.IsNullOrWhiteSpace(Model);

        /// <summary>Bản sao riêng của cấu hình này.</summary>
        public AiProviderOptions Copy() => new() { ApiKey = ApiKey, Model = Model, BaseUrl = BaseUrl, MaxTokens = MaxTokens };
    }

    /// <summary>Tên các nhà cung cấp AI dùng trong `Order` và trong câu báo lỗi / nhãn câu trả lời.</summary>
    public static class AiProviders
    {
        public const string Claude = "Claude";
        public const string Gemini = "Gemini";
        public const string OpenAI = "OpenAI";

        /// <summary>Thứ tự thử mặc định khi `Order` bỏ trống.</summary>
        public static readonly string[] DefaultOrder = [Claude, Gemini, OpenAI];

        /// <summary>Tên chuẩn (đúng hoa thường) của nhà cung cấp tên `name`; tên lạ thì null.</summary>
        public static string? Normalize(string? name) =>
            DefaultOrder.FirstOrDefault(n => string.Equals(n, name?.Trim(), StringComparison.OrdinalIgnoreCase));
    }
}
