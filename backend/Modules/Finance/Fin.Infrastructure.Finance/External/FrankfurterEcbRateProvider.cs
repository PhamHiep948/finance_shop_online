// Lấy tỷ giá EUR → USD của ECB qua dịch vụ miễn phí Frankfurter (api.frankfurter.dev).
using System.Globalization;
using System.Text.Json;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;
using Fin.Infrastructure.Finance.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.External
{
    /// <summary>Cài đặt IEcbRateProvider: gọi Frankfurter và giữ tạm kết quả trong bộ nhớ.</summary>
    public sealed class FrankfurterEcbRateProvider : IEcbRateProvider
    {
        private const string ApiBase = "https://api.frankfurter.dev/v1";
        private static readonly TimeSpan LatestTtl = TimeSpan.FromHours(6);

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptionsMonitor<EtsyOptions> _options;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<FrankfurterEcbRateProvider> _logger;
        private readonly SemaphoreSlim _fetchLock = new(1, 1);
        /// <summary>
        /// Tỷ giá theo ngày đã lấy. Tỷ giá ngày đã qua không bao giờ đổi nên giữ suốt thời gian chạy; _covered đánh dấu
        /// những ngày đã hỏi.
        /// </summary>
        private readonly Dictionary<DateOnly, decimal> _daily = [];
        private readonly HashSet<DateOnly> _covered = [];
        private (decimal Rate, string Date, DateTime FetchedAt)? _latest;

        /// <summary>Nhận HttpClient factory, cấu hình (tỷ giá tạm), đồng hồ và logger.</summary>
        public FrankfurterEcbRateProvider(
            IHttpClientFactory httpClientFactory,
            IOptionsMonitor<EtsyOptions> options,
            TimeProvider timeProvider,
            ILogger<FrankfurterEcbRateProvider> logger)
        {
            _httpClientFactory = httpClientFactory;
            _options = options;
            _timeProvider = timeProvider;
            _logger = logger;
        }

        /// <summary>Tỷ giá mới nhất; chỉ một lượt gọi mạng tại một thời điểm.</summary>
        public async Task<EcbRate> GetLatestAsync(CancellationToken cancellationToken)
        {
            await _fetchLock.WaitAsync(cancellationToken);
            try
            {
                return await GetLatestUnlockedAsync(cancellationToken);
            }
            finally
            {
                _fetchLock.Release();
            }
        }

        /// <summary>Nạp tỷ giá từng ngày của khoảng rồi tính trung bình theo tháng (làm tròn 4 chữ số).</summary>
        public async Task<Dictionary<string, decimal>> GetMonthlyAveragesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            await LoadDailyAsync(from, to, cancellationToken);
            lock (_daily)
            {
                return _daily.Where(p => p.Key >= from && p.Key <= to)
                    .GroupBy(p => p.Key.ToString("yyyy-MM", CultureInfo.InvariantCulture))
                    .ToDictionary(g => g.Key, g => decimal.Round(g.Average(p => p.Value), 4));
            }
        }

        /// <summary>Nạp rồi trả tỷ giá từng ngày trong khoảng (ngày nghỉ không có).</summary>
        public async Task<Dictionary<DateOnly, decimal>> GetDailyAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            await LoadDailyAsync(from, to, cancellationToken);
            lock (_daily)
            {
                return _daily.Where(p => p.Key >= from && p.Key <= to).ToDictionary(p => p.Key, p => p.Value);
            }
        }

        /// <summary>
        /// Lấy tỷ giá mới nhất, giữ tạm 6 giờ. Lỗi mạng thì dùng lại giá trị lấy được lần trước; chưa có lần nào thì dùng
        /// tỷ giá tạm trong cấu hình (Auto = false).
        /// </summary>
        private async Task<EcbRate> GetLatestUnlockedAsync(CancellationToken cancellationToken)
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            if (_latest is { } cached && now - cached.FetchedAt < LatestTtl)
            {
                return new EcbRate(cached.Rate, cached.Date, true);
            }

            try
            {
                using var doc = await GetJsonAsync($"{ApiBase}/latest?base=EUR&symbols=USD", cancellationToken);
                var rate = doc.RootElement.GetProperty("rates").GetProperty("USD").GetDecimal();
                var date = doc.RootElement.GetProperty("date").GetString() ?? string.Empty;
                _latest = (rate, date, now);
                return new EcbRate(rate, date, true);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
            {
                _logger.LogWarning(e, "Could not load the latest EUR/USD rate");
                return _latest is { } previous
                    ? new EcbRate(previous.Rate, previous.Date, true)
                    : new EcbRate(_options.CurrentValue.EurToUsd, string.Empty, false);
            }
        }

        /// <summary>
        /// Nạp tỷ giá từng ngày nếu khoảng còn ngày chưa hỏi. Bắt đầu sớm hơn 1 tuần để khoảng bắt đầu vào cuối tuần /
        /// ngày lễ vẫn có tỷ giá trước đó; không hỏi quá hôm nay. Hôm nay có thể chưa công bố nên không đánh dấu đã hỏi,
        /// lần sau hỏi lại. Lỗi mạng thì chỉ ghi log.
        /// </summary>
        private async Task LoadDailyAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            if (to > today)
            {
                to = today;
            }
            var start = from.AddDays(-7);

            await _fetchLock.WaitAsync(cancellationToken);
            try
            {
                bool missing;
                lock (_daily)
                {
                    missing = Enumerable.Range(0, Math.Max(0, to.DayNumber - start.DayNumber + 1)).Any(i => !_covered.Contains(start.AddDays(i)));
                }
                if (!missing)
                {
                    return;
                }

                try
                {
                    using var doc = await GetJsonAsync($"{ApiBase}/{Iso(start)}..{Iso(to)}?base=EUR&symbols=USD", cancellationToken);
                    lock (_daily)
                    {
                        foreach (var day in doc.RootElement.GetProperty("rates").EnumerateObject())
                        {
                            _daily[DateOnly.ParseExact(day.Name, "yyyy-MM-dd", CultureInfo.InvariantCulture)] = day.Value.GetProperty("USD").GetDecimal();
                        }
                        for (var d = start; d < today && d <= to; d = d.AddDays(1))
                        {
                            _covered.Add(d);
                        }
                    }
                }
                catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException)
                {
                    _logger.LogWarning(e, "Could not load daily EUR/USD rates");
                }
            }
            finally
            {
                _fetchLock.Release();
            }
        }

        /// <summary>Gọi GET (chờ tối đa 10 giây), lỗi HTTP thì ném lỗi, đọc kết quả JSON.</summary>
        private async Task<JsonDocument> GetJsonAsync(string url, CancellationToken cancellationToken)
        {
            using var client = _httpClientFactory.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(10);
            using var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();
            return JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        }

        /// <summary>Ngày dạng yyyy-MM-dd.</summary>
        private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
