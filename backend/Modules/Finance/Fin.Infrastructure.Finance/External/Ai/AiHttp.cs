// Gửi request JSON tới API của nhà cung cấp AI và đổi lỗi HTTP thành câu báo tiếng Việt dễ hiểu.
using System.Net.Http.Json;
using System.Text.Json;
using Fin.Infrastructure.Finance.Exceptions;

namespace Fin.Infrastructure.Finance.External.Ai
{
    /// <summary>Phần dùng chung của các nhà cung cấp AI gọi qua HTTP (Gemini, OpenAI-compatible) và Claude (khi đọc lỗi).</summary>
    public static class AiHttp
    {
        /// <summary>
        /// Gửi `body` dạng JSON tới `url` (kèm các header `headers`), trả về JSON câu trả lời. HTTP lỗi thì đổi thành
        /// AiException theo Describe; mất mạng hoặc quá thời gian chờ thì báo lỗi kết nối; người dùng tự hủy thì để lỗi hủy đi ra.
        /// </summary>
        public static async Task<JsonDocument> PostJsonAsync(HttpClient client, string url, IReadOnlyDictionary<string, string> headers, object body, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
            foreach (var (name, value) in headers)
            {
                request.Headers.TryAddWithoutValidation(name, value);
            }

            string text;
            int status;
            try
            {
                using var response = await client.SendAsync(request, cancellationToken);
                text = await response.Content.ReadAsStringAsync(cancellationToken);
                status = (int)response.StatusCode;
                if (response.IsSuccessStatusCode)
                {
                    return JsonDocument.Parse(text);
                }
            }
            catch (HttpRequestException e)
            {
                throw new AiException("không kết nối được, kiểm tra mạng Internet.", e);
            }
            catch (TaskCanceledException e) when (!cancellationToken.IsCancellationRequested)
            {
                throw new AiException("quá lâu không trả lời, thử lại sau.", e);
            }
            catch (JsonException e)
            {
                throw new AiException("trả về dữ liệu không đọc được.", e);
            }
            throw new AiException(Describe(status, text));
        }

        /// <summary>
        /// Câu báo tiếng Việt cho lỗi của API AI. `raw` là nội dung lỗi (có thể có chữ phía trước khối JSON
        /// {"error":{"message":…}} như lỗi của SDK Claude); `status` là mã HTTP (0 nếu không biết). Thứ tự xét: hết credit →
        /// key sai / thiếu quyền → không thấy model → quá nhiều câu hỏi → máy chủ lỗi → còn lại lấy câu báo gốc. Dấu hiệu
        /// hết credit / key sai tìm trong cả nội dung lỗi chứ không chỉ câu báo, vì OpenAI ghi "insufficient_quota" ở mã lỗi.
        /// </summary>
        public static string Describe(int status, string raw)
        {
            var detail = ErrorMessage(raw);
            var lower = raw.ToLowerInvariant();
            if (status == 402 || lower.Contains("credit") || lower.Contains("insufficient_quota") || lower.Contains("billing") || lower.Contains("depleted"))
            {
                return "tài khoản đã hết credit, nạp thêm ở trang thanh toán (Billing) rồi hỏi lại.";
            }
            if (status is 401 or 403 || lower.Contains("api key") || lower.Contains("api_key") || lower.Contains("authentication"))
            {
                return "API key không đúng hoặc không có quyền, nhập lại key ở phần Cài đặt AI.";
            }
            if (status == 404)
            {
                return "không tìm thấy model hoặc địa chỉ API, kiểm tra ô Model / Địa chỉ API ở phần Cài đặt AI.";
            }
            if (status == 429)
            {
                return "gửi quá nhiều câu hỏi trong thời gian ngắn hoặc hết hạn mức, thử lại sau ít phút.";
            }
            if (status >= 500)
            {
                return "máy chủ đang quá tải hoặc gặp lỗi, thử lại sau ít phút.";
            }
            return status > 0 ? $"lỗi {status}: {detail}" : $"lỗi: {detail}";
        }

        /// <summary>Lấy câu báo gốc trong khối JSON {"error":{"message":…}} của `raw`; không đọc được thì trả nguyên `raw`.</summary>
        private static string ErrorMessage(string raw)
        {
            var start = raw.IndexOf('{');
            if (start >= 0)
            {
                try
                {
                    using var doc = JsonDocument.Parse(raw[start..]);
                    if (doc.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object
                        && error.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                    {
                        return message.GetString()!.Trim();
                    }
                }
                catch (JsonException)
                {
                }
            }
            return raw.Trim();
        }
    }
}
