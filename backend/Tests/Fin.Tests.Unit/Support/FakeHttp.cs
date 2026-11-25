// Máy chủ HTTP giả cho test EtsyClient, HttpClient factory và thư mục tạm.
using System.Net;
using System.Text;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace Fin.Tests.Unit.Support
{
    /// <summary>
    /// Trả lời request HTTP theo danh sách luật (một phần địa chỉ → mã trạng thái, nội dung) và ghi lại mọi request.
    /// </summary>
    public sealed class FakeHttpHandler : HttpMessageHandler
    {
        private readonly List<(Func<string, bool> Match, Func<HttpRequestMessage, (HttpStatusCode Status, string Body)> Reply)> _rules = [];

        public List<HttpRequestMessage> Requests { get; } = [];

        /// <summary>Thêm luật: địa chỉ có chứa `urlPart` thì trả `body` với mã `status`.</summary>
        public FakeHttpHandler On(string urlPart, string body, HttpStatusCode status = HttpStatusCode.OK)
        {
            _rules.Add((url => url.Contains(urlPart, StringComparison.Ordinal), _ => (status, body)));
            return this;
        }

        /// <summary>Thêm luật tùy ý: điều kiện trên địa chỉ và hàm tạo câu trả lời.</summary>
        public FakeHttpHandler On(Func<string, bool> match, Func<HttpRequestMessage, (HttpStatusCode, string)> reply)
        {
            _rules.Add((match, reply));
            return this;
        }

        /// <summary>
        /// Ghi lại request rồi trả lời theo luật khớp cuối cùng (để test ghi đè luật chung bằng luật riêng); không khớp
        /// luật nào thì 404. Trả lời trên luồng khác như gọi mạng thật, để các request gửi cùng lúc thực sự chạy song song.
        /// </summary>
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            lock (Requests)
            {
                Requests.Add(request);
            }
            var url = request.RequestUri!.ToString();
            var rule = _rules.LastOrDefault(r => r.Match(url));
            var (status, body) = rule.Reply is null
                ? (HttpStatusCode.NotFound, "{\"error\":\"no fake for " + url + "\"}")
                : await Task.Run(() => rule.Reply(request), cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    /// <summary>HttpClient factory luôn tạo client gắn với handler giả.</summary>
    public sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        private readonly HttpMessageHandler _handler;

        /// <summary>Nhận handler giả dùng cho mọi client.</summary>
        public FakeHttpClientFactory(HttpMessageHandler handler)
        {
            _handler = handler;
        }

#pragma warning disable RS0030
        /// <summary>
        /// Tạo client quanh handler giả (không hủy handler khi client bị hủy). Đây chính là factory, nơi duy nhất được tạo
        /// client quanh một handler nên tắt cảnh báo cấm new HttpClient.
        /// </summary>
        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false);
#pragma warning restore RS0030
    }

    /// <summary>Môi trường chạy giả với thư mục tạm riêng cho mỗi test (lưu file token, chứng từ…).</summary>
    public sealed class TempHostEnvironment : IHostEnvironment, IDisposable
    {
        /// <summary>Tạo thư mục tạm ngẫu nhiên làm thư mục chạy.</summary>
        public TempHostEnvironment()
        {
            ContentRootPath = Path.Combine(Path.GetTempPath(), "fin-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(ContentRootPath);
        }

        public string EnvironmentName { get; set; } = "Test";
        public string ApplicationName { get; set; } = "Fin.Tests";
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();

        /// <summary>Xóa thư mục tạm; xóa không được thì bỏ qua (thư mục tạm còn sót lại không gây hại).</summary>
        public void Dispose()
        {
            try
            {
                Directory.Delete(ContentRootPath, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }
}
