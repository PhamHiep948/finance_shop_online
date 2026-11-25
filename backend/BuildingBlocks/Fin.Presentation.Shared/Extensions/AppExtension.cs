// Các hàm gắn middleware vào pipeline của ứng dụng.
using Fin.Presentation.Shared.Middlewares;
using Microsoft.AspNetCore.Builder;

namespace Fin.Presentation.Shared.Extensions
{
    /// <summary>Gắn middleware bắt lỗi và giao diện Swagger.</summary>
    public static class AppExtension
    {
        /// <summary>Gắn middleware bắt mọi lỗi và trả về JSON thống nhất.</summary>
        public static IApplicationBuilder UseErrorHandlingMiddleware(this IApplicationBuilder app)
        {
            return app.UseMiddleware<ErrorHandlerMiddleware>();
        }

        /// <summary>Bật trang Swagger để xem / thử API.</summary>
        public static IApplicationBuilder UseSwaggerExtension(this IApplicationBuilder app)
        {
            app.UseSwagger();
            return app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Finance Shop Etsy API v1"));
        }
    }
}
