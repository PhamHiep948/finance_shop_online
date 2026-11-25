// Etsy client, nguồn tỷ giá ECB và cấu hình Etsy giả dùng trong test.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;
using Fin.Infrastructure.Finance.Options;
using Microsoft.Extensions.Options;

namespace Fin.Tests.Unit.Support
{
    /// <summary>
    /// Etsy client giả: trả dữ liệu test chuẩn bị sẵn và ghi lại các khoảng ngày đã được hỏi. Các hàm đăng nhập / kết nối
    /// không dùng trong test nên ném NotSupportedException.
    /// </summary>
    public sealed class FakeEtsyClient : IEtsyClient
    {
        public List<EtsyListing> Listings { get; } = [];
        public List<EtsyReceipt> Receipts { get; } = [];
        public List<EtsyLedgerEntry> LedgerEntries { get; } = [];
        public List<(DateOnly From, DateOnly To)> ReceiptRanges { get; } = [];
        public List<(DateOnly From, DateOnly To)> LedgerRanges { get; } = [];

        /// <summary>Luôn sẵn sàng.</summary>
        public bool IsReady => true;

        /// <summary>Trả danh sách sản phẩm đã chuẩn bị.</summary>
        public Task<IReadOnlyList<EtsyListing>> GetListingsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<EtsyListing>>(Listings);

        /// <summary>Ghi lại khoảng ngày được hỏi, trả các đơn nằm trong khoảng.</summary>
        public Task<IReadOnlyList<EtsyReceipt>> GetPaidReceiptsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            ReceiptRanges.Add((from, to));
            return Task.FromResult<IReadOnlyList<EtsyReceipt>>(Receipts.Where(r => r.Created >= from && r.Created <= to).ToList());
        }

        /// <summary>Khi gán, đọc sao kê Etsy Payments sẽ lỗi với lỗi này (ví dụ token thiếu quyền).</summary>
        public Exception? LedgerError { get; set; }

        /// <summary>
        /// Ghi lại khoảng ngày được hỏi; có LedgerError thì báo lỗi, không thì trả các dòng sao kê trong khoảng.
        /// </summary>
        public Task<IReadOnlyList<EtsyLedgerEntry>> GetLedgerEntriesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            LedgerRanges.Add((from, to));
            if (LedgerError is not null)
            {
                return Task.FromException<IReadOnlyList<EtsyLedgerEntry>>(LedgerError);
            }
            return Task.FromResult<IReadOnlyList<EtsyLedgerEntry>>(LedgerEntries.Where(e => e.Created >= from && e.Created <= to).ToList());
        }

        public Task<EtsyConnectionStatus> GetStatusAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<string> CreateAuthorizeUrlAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task CompleteAuthorizationAsync(string code, string state, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Disconnect() => throw new NotSupportedException();

        /// <summary>Số lần dữ liệu giữ tạm bị xóa (nút "Làm mới").</summary>
        public int Invalidations { get; private set; }

        /// <summary>Đếm số lần được yêu cầu xóa dữ liệu giữ tạm.</summary>
        public void InvalidateCache() => Invalidations++;
    }

    /// <summary>Nguồn tỷ giá ECB giả: tỷ giá mới nhất và tỷ giá từng ngày do test chuẩn bị.</summary>
    public sealed class FakeEcbRateProvider : IEcbRateProvider
    {
        public Dictionary<DateOnly, decimal> Daily { get; } = [];
        public EcbRate Latest { get; set; } = new(1.1m, "2026-10-23", true);

        /// <summary>Trả tỷ giá mới nhất đã chuẩn bị.</summary>
        public Task<EcbRate> GetLatestAsync(CancellationToken cancellationToken) => Task.FromResult(Latest);

        /// <summary>Trung bình theo tháng của các tỷ giá ngày trong khoảng.</summary>
        public Task<Dictionary<string, decimal>> GetMonthlyAveragesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
            Task.FromResult(Daily.Where(p => p.Key >= from && p.Key <= to)
                .GroupBy(p => p.Key.ToString("yyyy-MM"))
                .ToDictionary(g => g.Key, g => decimal.Round(g.Average(p => p.Value), 4)));

        /// <summary>Các tỷ giá ngày nằm trong khoảng.</summary>
        public Task<Dictionary<DateOnly, decimal>> GetDailyAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken) =>
            Task.FromResult(Daily.Where(p => p.Key >= from && p.Key <= to).ToDictionary(p => p.Key, p => p.Value));
    }

    /// <summary>Tạo cấu hình Etsy cho test.</summary>
    public static class EtsyOptionsFor
    {
        /// <summary>Cấu hình Etsy của một shop thử, kèm các loại dòng quảng cáo thêm (nếu có).</summary>
        public static StaticOptionsMonitor<EtsyOptions> Shop(params string[] adLedgerTypes) =>
            new(new EtsyOptions { ApiKey = "key", SharedSecret = "secret", ShopId = "777", EuVatPercent = 19m, AdLedgerTypes = adLedgerTypes });
    }
}
