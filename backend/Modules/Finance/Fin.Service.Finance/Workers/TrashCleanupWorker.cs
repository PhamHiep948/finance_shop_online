// Tiến trình chạy một lần khi API khởi động: dọn khoản quá hạn trong thùng rác.
using System.Data.Common;
using Fin.Service.Finance.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Fin.Service.Finance.Workers
{
    /// <summary>Khi khởi động, xóa hẳn các khoản đã nằm trong thùng rác quá hạn.</summary>
    public sealed class TrashCleanupWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<TrashCleanupWorker> _logger;

        /// <summary>Nhận scope factory (để tạo unit of work) và logger.</summary>
        public TrashCleanupWorker(IServiceScopeFactory scopeFactory, ILogger<TrashCleanupWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        /// <summary>
        /// Xóa hẳn các khoản quá hạn và ghi log số khoản đã xóa. MySQL chưa chạy thì chỉ ghi cảnh báo để API vẫn khởi động;
        /// trang Thùng rác sẽ dọn lại ở lần mở tiếp theo.
        /// </summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var purged = await scope.ServiceProvider.GetRequiredService<TrashPurger>().PurgeExpiredAsync(stoppingToken);
                if (purged > 0)
                {
                    _logger.LogInformation("Removed {Count} entries that stayed in the trash too long", purged);
                }
            }
            catch (DbException e)
            {
                _logger.LogWarning(e, "Could not clean up the trash on start-up (database not ready)");
            }
        }
    }
}
