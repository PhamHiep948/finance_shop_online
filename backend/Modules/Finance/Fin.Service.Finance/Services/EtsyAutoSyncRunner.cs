// Chạy đồng bộ Etsy tự động: nhập đơn mới theo chu kỳ, cập nhật phí quảng cáo và lượt xem sản phẩm mỗi giờ.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Shared.Exceptions;
using Fin.Model.Dto.Finance.Responses;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fin.Service.Finance.Services
{
    /// <summary>
    /// Bộ chạy đồng bộ dùng chung cho cả tiến trình nền và nút "Chạy ngay": giữ trạng thái trong file, mỗi lúc chỉ một
    /// lượt chạy (lượt sau gặp lượt đang chạy thì bỏ qua).
    /// </summary>
    public sealed class EtsyAutoSyncRunner
    {
        /// <summary>Các chu kỳ đồng bộ đơn cho chọn (phút): 15, 30, 60, 360, 1440.</summary>
        public static readonly IReadOnlyList<int> Intervals = [15, 30, 60, 360, 1440];
        private const int MaxLookbackDays = 90;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IEtsyClient _etsyClient;
        private readonly IEtsyAutoSyncStateStore _stateStore;
        private readonly IOptionsMonitor<EtsyOptions> _options;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<EtsyAutoSyncRunner> _logger;
        private readonly SemaphoreSlim _runLock = new(1, 1);
        private EtsyAutoSyncState? _state;
        /// <summary>
        /// Đã thử cập nhật phí quảng cáo từ lúc khởi động chưa. Lần thử lỗi thì chờ 1 giờ, nhưng khởi động lại (ví dụ sau
        /// khi sửa lỗi) thì thử lại ngay.
        /// </summary>
        private bool _adsTriedSinceStart;

        /// <summary>Nhận scope factory, Etsy client, nơi lưu trạng thái, cấu hình Etsy, đồng hồ và logger.</summary>
        public EtsyAutoSyncRunner(
            IServiceScopeFactory scopeFactory,
            IEtsyClient etsyClient,
            IEtsyAutoSyncStateStore stateStore,
            IOptionsMonitor<EtsyOptions> options,
            TimeProvider timeProvider,
            ILogger<EtsyAutoSyncRunner> logger)
        {
            _scopeFactory = scopeFactory;
            _etsyClient = etsyClient;
            _stateStore = stateStore;
            _options = options;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        /// <summary>Etsy đã sẵn sàng (có key và đã kết nối).</summary>
        public bool IsReady => _etsyClient.IsReady;

        /// <summary>Trạng thái hiện tại; đọc từ file ở lần dùng đầu tiên.</summary>
        private EtsyAutoSyncState State => _state ??= _stateStore.Load();

        /// <summary>Giờ máy hiện tại.</summary>
        private DateTime LocalNow => _timeProvider.GetLocalNow().DateTime;

        /// <summary>Trạng thái gửi cho frontend, kèm thời điểm chạy tiếp theo (chỉ khi đã bật và Etsy sẵn sàng).</summary>
        public EtsyAutoSyncResponse Status()
        {
            var state = State;
            DateTime? nextRun = null;
            if (state.Enabled && _etsyClient.IsReady)
            {
                nextRun = state.LastRunAt is null ? LocalNow : state.LastRunAt.Value.AddMinutes(state.IntervalMinutes);
            }

            return new EtsyAutoSyncResponse
            {
                Enabled = state.Enabled,
                IntervalMinutes = state.IntervalMinutes,
                LookbackDays = state.LookbackDays,
                LastRunAt = state.LastRunAt,
                LastImported = state.LastImported,
                TotalImported = state.TotalImported,
                LastAdsImported = state.LastAdsImported,
                AdsLastRunAt = state.AdsLastRunAt,
                AdsError = state.AdsError,
                LastError = state.LastError,
                Running = _runLock.CurrentCount == 0,
                Ready = _etsyClient.IsReady,
                NextRunAt = nextRun,
                Intervals = Intervals,
            };
        }

        /// <summary>
        /// Bật / tắt đồng bộ đơn và đổi chu kỳ (chỉ nhận chu kỳ trong danh sách), lưu file rồi trả trạng thái mới.
        /// </summary>
        public EtsyAutoSyncResponse Configure(bool enabled, int intervalMinutes)
        {
            State.Enabled = enabled;
            if (Intervals.Contains(intervalMinutes))
            {
                State.IntervalMinutes = intervalMinutes;
            }
            _stateStore.Save(State);
            return Status();
        }

        /// <summary>Đến lúc đồng bộ đơn chưa: đã bật, Etsy sẵn sàng, và chưa chạy lần nào hoặc đã qua một chu kỳ.</summary>
        public bool IsDue()
        {
            var state = State;
            return state.Enabled && _etsyClient.IsReady
                && (state.LastRunAt is null || LocalNow - state.LastRunAt >= TimeSpan.FromMinutes(state.IntervalMinutes));
        }

        /// <summary>Chu kỳ cập nhật phí quảng cáo: mỗi giờ.</summary>
        private static readonly TimeSpan AdsEvery = TimeSpan.FromHours(1);
        /// <summary>Số tháng về trước được giữ khớp phí quảng cáo với Etsy.</summary>
        private const int AdsMonthsBack = 11;

        /// <summary>
        /// Đến lúc cập nhật phí quảng cáo chưa: phí quảng cáo được ghi thành khoản chi ngay khi Etsy tính và cập nhật mỗi giờ,
        /// không phụ thuộc việc bật đồng bộ đơn; vừa khởi động thì chạy ngay.
        /// </summary>
        public bool IsAdsDue()
        {
            var state = State;
            return _etsyClient.IsReady
                && (!_adsTriedSinceStart || state.AdsLastRunAt is null || LocalNow - state.AdsLastRunAt >= AdsEvery);
        }

        /// <summary>
        /// Ghi lượt xem / yêu thích sản phẩm của hôm nay cùng lượt cập nhật phí quảng cáo mỗi giờ, để ngày nào app chạy
        /// cũng có số dù không mở trang sản phẩm. Lỗi ở đây chỉ ghi log, không chặn phần phí quảng cáo.
        /// </summary>
        private async Task RecordListingStatsAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            try
            {
                var stats = services.GetRequiredService<EtsyListingStats>();
                await stats.RecordAsync(await _etsyClient.GetListingsAsync(cancellationToken), cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning(e, "Could not record today's Etsy listing views");
            }
        }

        /// <summary>
        /// Một lượt cập nhật phí quảng cáo (đang có lượt khác chạy thì bỏ qua): ghi lượt xem sản phẩm → cập nhật khoản chi
        /// quảng cáo từ 11 tháng trước đến tháng này → lưu số tháng đã ghi / cập nhật hoặc lỗi, thời điểm chạy vào file.
        /// </summary>
        public async Task RunAdsAsync(CancellationToken cancellationToken)
        {
            if (!await _runLock.WaitAsync(0, cancellationToken))
            {
                return;
            }

            _adsTriedSinceStart = true;
            try
            {
                using var scope = _scopeFactory.CreateScope();
                await RecordListingStatsAsync(scope.ServiceProvider, cancellationToken);
                var importer = scope.ServiceProvider.GetRequiredService<EtsyAdsImporter>();
                var thisMonth = new DateOnly(LocalNow.Year, LocalNow.Month, 1);
                var result = await importer.SyncAsync(thisMonth.AddMonths(-AdsMonthsBack), thisMonth, "Tự cập nhật phí quảng cáo từ Etsy", cancellationToken);
                State.LastAdsImported = result.Created + result.Updated;
                State.AdsError = null;
                if (State.LastAdsImported > 0)
                {
                    _logger.LogInformation("Etsy ad spend: {Created} months written, {Updated} updated", result.Created, result.Updated);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                State.LastAdsImported = 0;
                State.AdsError = e.Message;
                _logger.LogWarning(e, "Could not bring the Etsy ad spend up to date");
            }
            finally
            {
                State.AdsLastRunAt = LocalNow;
                _stateStore.Save(State);
                _runLock.Release();
            }
        }

        /// <summary>
        /// Một lượt đồng bộ đơn (đang có lượt khác chạy thì bỏ qua): lấy đơn đã thanh toán trong số ngày nhìn lại (1–90) →
        /// đổi thành dữ liệu khoản thu → nhập đơn chưa có → lưu số đơn đã nhập hoặc lỗi, thời điểm chạy vào file.
        /// </summary>
        public async Task RunOnceAsync(CancellationToken cancellationToken)
        {
            if (!await _runLock.WaitAsync(0, cancellationToken))
            {
                return;
            }

            try
            {
                var to = DateOnly.FromDateTime(LocalNow);
                var from = to.AddDays(-Math.Clamp(State.LookbackDays, 1, MaxLookbackDays));
                using var scope = _scopeFactory.CreateScope();
                var importer = scope.ServiceProvider.GetRequiredService<EtsyOrderImporter>();

                var receipts = await _etsyClient.GetPaidReceiptsAsync(from, to, cancellationToken);
                var orders = receipts.Select(r => EtsyOrderMapper.Map(r, _options.CurrentValue.EuVatPercent)).ToList();
                var result = await importer.ImportAsync(orders, "Tự động đồng bộ từ Etsy", cancellationToken);

                State.LastImported = result.Imported;
                State.TotalImported += result.Imported;
                State.LastError = null;
                if (result.Imported > 0)
                {
                    _logger.LogInformation("Etsy auto sync imported {Count} new orders", result.Imported);
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                State.LastImported = 0;
                State.LastError = e is ApiException or HttpRequestException ? e.Message : "Lỗi khi đồng bộ: " + e.Message;
                _logger.LogWarning(e, "Etsy auto sync failed");
            }
            finally
            {
                State.LastRunAt = LocalNow;
                _stateStore.Save(State);
                _runLock.Release();
            }
        }
    }
}
