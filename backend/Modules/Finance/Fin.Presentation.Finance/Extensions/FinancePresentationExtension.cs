// Đăng ký toàn bộ module tài chính (hạ tầng và nghiệp vụ) vào DI.
using Fin.Infrastructure.Finance;
using Fin.Service.Finance.Extensions;
using Fin.Service.Finance.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Fin.Presentation.Finance.Extensions
{
    /// <summary>Điểm đăng ký module tài chính cho Host.</summary>
    public static class FinancePresentationExtension
    {
        /// <summary>
        /// Đăng ký tầng hạ tầng (database, Etsy, lưu file…) rồi tầng nghiệp vụ (MediatR, dịch vụ, tiến trình nền).
        /// </summary>
        public static IServiceCollection AddFinanceExtension(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddFinanceInfrastructure(configuration);
            services.AddFinanceServiceLayer();
            return services;
        }

        /// <summary>
        /// Chạy một lần khi API khởi động: chuyển key / token Etsy kiểu một shop sang danh sách shop (xem
        /// EtsyLegacyShopMigrator).
        /// </summary>
        public static async Task MoveLegacyEtsyKeysAsync(this IServiceProvider services)
        {
            using var scope = services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<EtsyLegacyShopMigrator>().RunAsync(CancellationToken.None);
        }
    }
}
