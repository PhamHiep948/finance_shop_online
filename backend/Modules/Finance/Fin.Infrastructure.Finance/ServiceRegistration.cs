// Đăng ký mọi dịch vụ hạ tầng của module tài chính vào DI.
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.External;
using Fin.Infrastructure.Finance.External.Ai;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Finance.Repositories;
using Fin.Infrastructure.Finance.Seed;
using Fin.Infrastructure.Finance.Storage;
using Fin.Infrastructure.Finance.UnitOfWorks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Fin.Infrastructure.Finance
{
    /// <summary>Đăng ký hạ tầng: cấu hình, database, repository, lưu file, Etsy, tỷ giá ECB, AI.</summary>
    public static class ServiceRegistration
    {
        /// <summary>
        /// Luồng: nạp cấu hình (Etsy, khóa sổ, nơi lưu file, AI) → đồng hồ hệ thống, HttpClient → DbContext MySQL (thiếu chuỗi kết
        /// nối thì báo lỗi ngay) → các repository và unit of work → dịch vụ lưu file chứng từ, trạng thái đồng bộ, Etsy
        /// client, nguồn tỷ giá ECB, các nhà cung cấp AI (Claude, Gemini, OpenAI) và nơi lưu cài đặt AI → công cụ chuẩn bị database và tạo dữ liệu mặc định.
        /// </summary>
        public static IServiceCollection AddFinanceInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<EtsyOptions>(configuration.GetSection(EtsyOptions.SectionName));
            services.Configure<PeriodLockOptions>(configuration.GetSection(PeriodLockOptions.SectionName));
            services.Configure<FinanceStorageOptions>(configuration.GetSection(FinanceStorageOptions.SectionName));
            services.Configure<AiOptions>(configuration.GetSection(AiOptions.SectionName));
            services.TryAddSingleton(TimeProvider.System);
            services.AddHttpClient();

            services.AddDbContext<FinanceContext>(options =>
            {
                var connectionString = configuration.GetConnectionString(FinanceDatabaseOptions.ConnectionStringName)
                    ?? throw new InvalidOperationException($"Connection string 'ConnectionStrings:{FinanceDatabaseOptions.ConnectionStringName}' is not configured.");
                var serverVersion = ServerVersion.Parse(configuration[FinanceDatabaseOptions.ServerVersionKey] ?? FinanceDatabaseOptions.DefaultServerVersion);
                options.UseMySql(connectionString, serverVersion, mySql => mySql.MigrationsAssembly(typeof(FinanceContext).Assembly.FullName));
            });

            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<ILedgerEntryRepository, LedgerEntryRepository>();
            services.AddScoped<IAttachmentRepository, AttachmentRepository>();
            services.AddScoped<IAuditLogRepository, AuditLogRepository>();
            services.AddScoped<IFxMonthlyRateRepository, FxMonthlyRateRepository>();
            services.AddScoped<IFxDailyRateRepository, FxDailyRateRepository>();
            services.AddScoped<ICategoryGroupRepository, CategoryGroupRepository>();
            services.AddScoped<ITranslationRepository, TranslationRepository>();
            services.AddScoped<IEtsyListingStatRepository, EtsyListingStatRepository>();
            services.AddScoped<IFinanceUnitOfWork, FinanceUnitOfWork>();

            services.AddSingleton<FinanceStoragePaths>();
            services.AddSingleton<IAttachmentFileStore, LocalAttachmentFileStore>();
            services.AddSingleton<IEtsyAutoSyncStateStore, FileEtsyAutoSyncStateStore>();
            services.AddSingleton<IEtsyClient, EtsyClient>();
            services.AddSingleton<IEcbRateProvider, FrankfurterEcbRateProvider>();
            services.AddSingleton<IAiProvider, ClaudeProvider>();
            services.AddSingleton<IAiProvider, GeminiProvider>();
            services.AddSingleton<IAiProvider, OpenAiProvider>();
            services.AddSingleton<IAiChatClient, AiChatClient>();
            services.AddSingleton<IAiSettingsStore, FileAiSettingsStore>();

            services.AddScoped<LegacyDatabaseBaseline>();
            services.AddScoped<FinanceSeeder>();

            return services;
        }
    }
}
