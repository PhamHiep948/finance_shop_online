// Đăng ký tầng nghiệp vụ (MediatR, validator, dịch vụ, tiến trình chạy nền) vào DI.
using FluentValidation;
using Fin.Infrastructure.Shared.Behaviours;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.Workers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fin.Service.Finance.Extensions
{
    /// <summary>Đăng ký tầng nghiệp vụ của module tài chính.</summary>
    public static class FinanceServiceExtensions
    {
        /// <summary>
        /// Đăng ký mọi handler MediatR và validator trong assembly, gắn bước kiểm tra dữ liệu trước handler, các dịch vụ
        /// nghiệp vụ (khóa sổ, lịch sử, nhập Etsy, thùng rác…) và hai tiến trình chạy nền (đồng bộ Etsy, dọn thùng rác).
        /// </summary>
        public static IServiceCollection AddFinanceServiceLayer(this IServiceCollection services)
        {
            var assembly = typeof(FinanceServiceExtensions).Assembly;

            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(assembly);
                cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            });
            services.AddValidatorsFromAssembly(assembly);
            services.TryAddSingleton(TimeProvider.System);

            services.AddSingleton<PeriodLockPolicy>();
            services.AddScoped<AuditTrail>();
            services.AddScoped<EtsyOrderImporter>();
            services.AddScoped<EtsyAdsImporter>();
            services.AddScoped<EtsyListingStats>();
            services.AddScoped<EtsyShopAccess>();
            services.AddScoped<EtsyLegacyShopMigrator>();
            services.AddScoped<TrashPurger>();
            services.AddSingleton<EtsyAutoSyncRunner>();

            services.AddHostedService<EtsyAutoSyncWorker>();
            services.AddHostedService<TrashCleanupWorker>();

            return services;
        }
    }
}
