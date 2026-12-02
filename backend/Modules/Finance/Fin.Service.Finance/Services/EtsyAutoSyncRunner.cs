// Chạy đồng bộ Etsy tự động cho mọi shop đã kết nối: nhập đơn mới theo chu kỳ, cập nhật phí quảng cáo và lượt xem sản phẩm mỗi giờ.
using Fin.Domain.Finance.Entities;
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
    /// lượt chạy (lượt sau gặp lượt đang chạy thì bỏ qua). Mỗi lượt chạy lần lượt qua các shop đã kết nối Etsy; shop
    /// này lỗi thì vẫn chạy tiếp shop khác, lỗi được ghi kèm tên shop.
    /// </summary>
    public sealed class EtsyAutoSyncRunner
    {
        /// <summary>Các chu kỳ đồng bộ đơn cho chọn (phút): 15, 30, 60, 360, 1440.</summary>
        public static readonly IReadOnlyList<int> Intervals = [15, 30, 60, 360, 1440];
        private const int MaxLookbackDays = 90;

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IEtsyClients _etsyClients;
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

        /// <summary>Nhận scope factory, Etsy client của các shop, nơi lưu trạng thái, cấu hình Etsy, đồng hồ và logger.</summary>
        public EtsyAutoSyncRunner(
            IServiceScopeFactory scopeFactory,
            IEtsyClients etsyClients,
            IEtsyAutoSyncStateStore stateStore,
            IOptionsMonitor<EtsyOptions> options,
            TimeProvider timeProvider,
            ILogger<EtsyAutoSyncRunner> logger)
        {
            _scopeFactory = scopeFactory;
            _etsyClients = etsyClients;
            _stateStore = stateStore;
            _options = options;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        /// <summary>Có ít nhất một shop đã sẵn sàng (có key và đã kết nối Etsy).</summary>
        public bool IsReady => _etsyClients.ReadyShopIds().Count > 0;

        /// <summary>Trạng thái hiện tại; đọc từ file ở lần dùng đầu tiên.</summary>
        private EtsyAutoSyncState State => _state ??= _stateStore.Load();

        /// <summary>Giờ máy hiện tại.</summary>
        private DateTime LocalNow => _timeProvider.GetLocalNow().DateTime;

        /// <summary>Trạng thái gửi cho frontend, kèm thời điểm chạy tiếp theo (chỉ khi đã bật và Etsy sẵn sàng).</summary>
        public EtsyAutoSyncResponse Status()
        {
            var state = State;
            DateTime? nextRun = null;
            if (state.Enabled && IsReady)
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
                Ready = IsReady,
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
            return state.Enabled && IsReady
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
            return IsReady
                && (!_adsTriedSinceStart || state.AdsLastRunAt is null || LocalNow - state.AdsLastRunAt >= AdsEvery);
        }

        /// <summary>
        /// Ghi lượt xem / yêu thích sản phẩm của hôm nay cùng lượt cập nhật phí quảng cáo mỗi giờ, để ngày nào app chạy
        /// cũng có số dù không mở trang sản phẩm. Lỗi ở đây chỉ ghi log, không chặn phần phí quảng cáo.
        /// </summary>
        private async Task RecordListingStatsAsync(IServiceProvider services, long shopId, CancellationToken cancellationToken)
        {
            try
            {
                var stats = services.GetRequiredService<EtsyListingStats>();
                await stats.RecordAsync(shopId, await _etsyClients.For(shopId).GetListingsAsync(cancellationToken), cancellationToken);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning(e, "Could not record today's Etsy listing views of shop {ShopId}", shopId);
            }
        }

        /// <summary>Các shop (còn trong database) đã kết nối Etsy, theo thứ tự tạo.</summary>
        private async Task<List<Shop>> ReadyShopsAsync(IServiceProvider services, CancellationToken cancellationToken)
        {
            var ready = _etsyClients.ReadyShopIds().ToHashSet();
            var shops = await services.GetRequiredService<IFinanceUnitOfWork>().ShopRepository.GetAllAsync(cancellationToken);
            return shops.Where(x => ready.Contains(x.Id)).ToList();
        }

        /// <summary>Câu lỗi của một shop, kèm tên shop khi có nhiều shop để biết shop nào lỗi.</summary>
        private static string ShopError(Shop shop, int shopCount, Exception e)
        {
            var message = e is ApiException or HttpRequestException ? e.Message : "Lỗi khi đồng bộ: " + e.Message;
            return shopCount > 1 ? $"{shop.Name}: {message}" : message;
        }

        /// <summary>
        /// Một lượt cập nhật phí quảng cáo (đang có lượt khác chạy thì bỏ qua), với từng shop đã kết nối: ghi lượt xem sản
        /// phẩm → cập nhật khoản chi quảng cáo từ 11 tháng trước đến tháng này. Cuối cùng lưu tổng số tháng đã ghi / cập
        /// nhật, lỗi của các shop (nếu có) và thời điểm chạy vào file.
        /// </summary>
        public async Task RunAdsAsync(CancellationToken cancellationToken)
        {
            if (!await _runLock.WaitAsync(0, cancellationToken))
            {
                return;
            }

            _adsTriedSinceStart = true;
            var written = 0;
            var errors = new List<string>();
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var shops = await ReadyShopsAsync(scope.ServiceProvider, cancellationToken);
                var importer = scope.ServiceProvider.GetRequiredService<EtsyAdsImporter>();
                var thisMonth = new DateOnly(LocalNow.Year, LocalNow.Month, 1);
                foreach (var shop in shops)
                {
                    await RecordListingStatsAsync(scope.ServiceProvider, shop.Id, cancellationToken);
                    try
                    {
                        var result = await importer.SyncAsync(shop.Id, thisMonth.AddMonths(-AdsMonthsBack), thisMonth, "Tự cập nhật phí quảng cáo từ Etsy", cancellationToken);
                        written += result.Created + result.Updated;
                        if (result.Created + result.Updated > 0)
                        {
                            _logger.LogInformation("Etsy ad spend of shop {ShopId}: {Created} months written, {Updated} updated", shop.Id, result.Created, result.Updated);
                        }
                    }
                    catch (Exception e) when (e is not OperationCanceledException)
                    {
                        errors.Add(shops.Count > 1 ? $"{shop.Name}: {e.Message}" : e.Message);
                        _logger.LogWarning(e, "Could not bring the Etsy ad spend of shop {ShopId} up to date", shop.Id);
                    }
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                errors.Add(e.Message);
                _logger.LogWarning(e, "Could not bring the Etsy ad spend up to date");
            }
            finally
            {
                State.LastAdsImported = written;
                State.AdsError = errors.Count > 0 ? string.Join(" · ", errors) : null;
                State.AdsLastRunAt = LocalNow;
                _stateStore.Save(State);
                _runLock.Release();
            }
        }

        /// <summary>
        /// Một lượt đồng bộ đơn (đang có lượt khác chạy thì bỏ qua), với từng shop đã kết nối: lấy đơn đã thanh toán trong
        /// số ngày nhìn lại (1–90) → đổi thành dữ liệu khoản thu → nhập đơn chưa có vào shop đó. Cuối cùng lưu tổng số đơn
        /// đã nhập, lỗi của các shop (nếu có) và thời điểm chạy vào file.
        /// </summary>
        public async Task RunOnceAsync(CancellationToken cancellationToken)
        {
            if (!await _runLock.WaitAsync(0, cancellationToken))
            {
                return;
            }

            var imported = 0;
            var errors = new List<string>();
            try
            {
                var to = DateOnly.FromDateTime(LocalNow);
                var from = to.AddDays(-Math.Clamp(State.LookbackDays, 1, MaxLookbackDays));
                using var scope = _scopeFactory.CreateScope();
                var importer = scope.ServiceProvider.GetRequiredService<EtsyOrderImporter>();
                var shops = await ReadyShopsAsync(scope.ServiceProvider, cancellationToken);
                foreach (var shop in shops)
                {
                    try
                    {
                        var receipts = await _etsyClients.For(shop.Id).GetPaidReceiptsAsync(from, to, cancellationToken);
                        var orders = receipts.Select(r => EtsyOrderMapper.Map(r, _options.CurrentValue.EuVatPercent)).ToList();
                        var result = await importer.ImportAsync(orders, shop.Id, "Tự động đồng bộ từ Etsy", cancellationToken);
                        imported += result.Imported;
                        if (result.Imported > 0)
                        {
                            _logger.LogInformation("Etsy auto sync imported {Count} new orders of shop {ShopId}", result.Imported, shop.Id);
                        }
                    }
                    catch (Exception e) when (e is not OperationCanceledException)
                    {
                        errors.Add(ShopError(shop, shops.Count, e));
                        _logger.LogWarning(e, "Etsy auto sync of shop {ShopId} failed", shop.Id);
                    }
                }
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                errors.Add("Lỗi khi đồng bộ: " + e.Message);
                _logger.LogWarning(e, "Etsy auto sync failed");
            }
            finally
            {
                State.LastImported = imported;
                State.TotalImported += imported;
                State.LastError = errors.Count > 0 ? string.Join(" · ", errors) : null;
                State.LastRunAt = LocalNow;
                _stateStore.Save(State);
                _runLock.Release();
            }
        }
    }
}
