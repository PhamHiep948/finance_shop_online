// Tiến trình chạy nền: tự đồng bộ đơn và phí quảng cáo Etsy theo chu kỳ.
using Fin.Service.Finance.Services;
using Microsoft.Extensions.Hosting;

namespace Fin.Service.Finance.Workers
{
    /// <summary>Chạy nền suốt thời gian API chạy, mỗi phút kiểm tra xem đến lúc đồng bộ chưa.</summary>
    public sealed class EtsyAutoSyncWorker : BackgroundService
    {
        private readonly EtsyAutoSyncRunner _runner;
        private readonly TimeProvider _timeProvider;

        /// <summary>Nhận bộ chạy đồng bộ và đồng hồ.</summary>
        public EtsyAutoSyncWorker(EtsyAutoSyncRunner runner, TimeProvider timeProvider)
        {
            _runner = runner;
            _timeProvider = timeProvider;
        }

        /// <summary>
        /// Mỗi phút: đến hạn đồng bộ đơn thì chạy, đến hạn cập nhật phí quảng cáo thì chạy. Kiểm tra mỗi phút để đổi chu kỳ
        /// hay bật / tắt có hiệu lực ngay, không cần khởi động lại.
        /// </summary>
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), _timeProvider);
            do
            {
                if (_runner.IsDue())
                {
                    await _runner.RunOnceAsync(stoppingToken);
                }
                if (_runner.IsAdsDue())
                {
                    await _runner.RunAdsAsync(stoppingToken);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
