// Đăng ký dịch vụ dùng chung cho API: phiên bản API và Swagger.
using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;

namespace Fin.Presentation.Shared.Extensions
{
    /// <summary>Đăng ký phiên bản API và Swagger.</summary>
    public static class ServiceExtension
    {
        /// <summary>
        /// Bật đánh phiên bản API (mặc định v1). Nhóm Swagger đặt tên dạng "v1" để khớp với đoạn /v1/ trong địa chỉ API.
        /// </summary>
        public static IServiceCollection AddApiVersioningExtension(this IServiceCollection services)
        {
            services
                .AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                })
                .AddMvc()
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";
                    options.SubstituteApiVersionInUrl = true;
                });

            return services;
        }

        /// <summary>Đăng ký Swagger với tên và mô tả của API.</summary>
        public static IServiceCollection AddSwaggerExtension(this IServiceCollection services)
        {
            services.AddSwaggerGen(c => c.SwaggerDoc("v1", new OpenApiInfo
            {
                Version = "v1",
                Title = "Finance Shop Etsy API",
                Description = "Thu chi, báo cáo, tỷ giá và đồng bộ đơn Etsy của shop.",
            }));

            return services;
        }
    }
}
