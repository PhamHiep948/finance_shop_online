// Cho backend phục vụ luôn thư mục frontend (HTML / CSS / JS) tại cùng địa chỉ với API.
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace Fin.Presentation.Shared.Extensions
{
    /// <summary>Phục vụ file tĩnh của frontend.</summary>
    public static class FrontendExtension
    {
        /// <summary>
        /// Phục vụ thư mục frontend (đường dẫn tương đối so với thư mục chạy). Không cấu hình hoặc thư mục không có
        /// thì bỏ qua. Mở / là ra index.html. Trình duyệt luôn hỏi lại file (no-cache, không đổi thì nhận 304), nên sửa
        /// JS / CSS xong chỉ cần tải lại trang là thấy.
        /// </summary>
        public static IApplicationBuilder UseStaticFrontend(this IApplicationBuilder app, IWebHostEnvironment environment, string? relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                return app;
            }

            var folder = Path.GetFullPath(Path.Combine(environment.ContentRootPath, relativePath));
            if (!Directory.Exists(folder))
            {
                return app;
            }

            var files = new PhysicalFileProvider(folder);
            app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
            return app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = files,
                OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache",
            });
        }
    }
}
