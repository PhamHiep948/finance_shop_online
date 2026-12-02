// Test EtsyClient với máy chủ Etsy giả trả JSON đúng dạng Open API v3.
using System.Net;
using System.Text.Json;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.External;
using Fin.Infrastructure.Finance.Models;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Finance.Storage;
using Fin.Tests.Unit.Support;

namespace Fin.Tests.Unit.Services
{
    /// <summary>Kiểm tra EtsyClient: đọc sản phẩm, sao kê, đơn, xử lý lỗi / quyền, đọc song song và giữ tạm.</summary>
    public sealed class EtsyClientTests : IDisposable
    {
        private const string Api = "https://openapi.etsy.com/v3/application";

        private readonly TempHostEnvironment _host = new();
        private readonly FakeHttpHandler _http = new();
        private const long ShopId = 1;

        private readonly FileEtsyShopSecretStore _secrets;
        private readonly EtsyClient _client;

        /// <summary>
        /// Chuẩn bị máy chủ giả, thư mục tạm, key của shop 1 (mã shop Etsy 777) và một token hợp lệ như đã bấm "Kết nối Etsy"
        /// trước đó.
        /// </summary>
        public EtsyClientTests()
        {
            var paths = new FinanceStoragePaths(_host, Microsoft.Extensions.Options.Options.Create(new FinanceStorageOptions()));
            _secrets = new FileEtsyShopSecretStore(paths);
            _secrets.Update(ShopId, s =>
            {
                s.ApiKey = "key";
                s.SharedSecret = "secret";
                s.EtsyShopId = "777";
                s.Token = new EtsyToken("access-1", "refresh-1", new DateTime(2099, 1, 1), "777");
            });
            _client = new EtsyClient(ShopId, new FakeHttpClientFactory(_http), EtsyOptionsFor.Shop(),
                _secrets, new FixedTimeProvider(new DateTime(2026, 10, 24, 10, 0, 0)));
        }

        /// <summary>Xóa thư mục tạm.</summary>
        public void Dispose() => _host.Dispose();

        /// <summary>Giây Unix của 12 giờ trưa ngày đã cho.</summary>
        private static long Noon(int year, int month, int day) =>
            new DateTimeOffset(year, month, day, 12, 0, 0, TimeZoneInfo.Local.GetUtcOffset(new DateTime(year, month, day))).ToUnixTimeSeconds();

        /// <summary>JSON một trang kết quả Etsy (count + results).</summary>
        private static string Page(IEnumerable<object> results) => JsonSerializer.Serialize(new { count = results.Count(), results });

        /// <summary>JSON một sản phẩm Etsy thử.</summary>
        private static object ListingJson(long id, int views = 10) => new
        {
            listing_id = id,
            title = $"Listing {id}",
            state = "active",
            url = $"https://www.etsy.com/listing/{id}",
            views,
            num_favorers = 3,
            quantity = 2,
            price = new { amount = 2490, divisor = 100, currency_code = "eur" },
        };

        // ---- Sản phẩm

        /// <summary>Sản phẩm đọc đúng lượt xem, yêu thích, giá và ảnh nhỏ.</summary>
        [Fact]
        public async Task Listings_map_views_favorites_price_and_thumbnail()
        {
            _http.On("state=active", Page([new
            {
                listing_id = 1500000001L,
                title = "Häkelblumen Lilie",
                state = "active",
                url = "https://www.etsy.com/listing/1500000001",
                views = 4821,
                num_favorers = 612,
                quantity = 7,
                price = new { amount = 2490, divisor = 100, currency_code = "EUR" },
                images = new[] { new { url_75x75 = "https://i/75.jpg", url_170x135 = "https://i/170.jpg" } },
            }]));
            _http.On("state=sold_out", Page([]));

            var listing = Assert.Single(await _client.GetListingsAsync(CancellationToken.None));

            Assert.Equal((1500000001L, "Häkelblumen Lilie", "active", "https://www.etsy.com/listing/1500000001"),
                (listing.ListingId, listing.Title, listing.State, listing.Url));
            Assert.Equal((4821, 612, 7), (listing.Views, listing.Favorites, listing.Quantity));
            Assert.Equal((24.9m, "EUR", "https://i/170.jpg"), (listing.Price, listing.Currency, listing.ImageUrl));
        }

        /// <summary>Đọc cả sản phẩm đang bán và hết hàng, kèm ảnh, của đúng shop.</summary>
        [Fact]
        public async Task Listings_read_active_and_sold_out_with_images_for_the_shop()
        {
            _http.On("state=active", Page([ListingJson(1)]));
            _http.On("state=sold_out", Page([ListingJson(2)]));

            var listings = await _client.GetListingsAsync(CancellationToken.None);

            Assert.Equal([1L, 2L], listings.Select(l => l.ListingId));
            Assert.All(_http.Requests, r =>
            {
                Assert.StartsWith($"{Api}/shops/777/listings?", r.RequestUri!.ToString());
                Assert.Contains("includes=Images", r.RequestUri.Query);
                Assert.Equal("Bearer access-1", r.Headers.Authorization!.ToString());
                Assert.Equal("key:secret", r.Headers.GetValues("x-api-key").Single());
            });
        }

        /// <summary>Sản phẩm thiếu trường vẫn đọc được.</summary>
        [Fact]
        public async Task A_listing_with_missing_fields_still_maps()
        {
            _http.On("state=active", Page([new { listing_id = 9L }]));
            _http.On("state=sold_out", Page([]));

            var listing = Assert.Single(await _client.GetListingsAsync(CancellationToken.None));

            Assert.Equal((string.Empty, 0, 0, 0m, "USD", (string?)null), (listing.Title, listing.Views, listing.Favorites, listing.Price, listing.Currency, listing.ImageUrl));
        }

        /// <summary>Đọc hết các trang cho đến trang chưa đầy.</summary>
        [Fact]
        public async Task Every_page_is_read_until_a_short_one()
        {
            _http.On("state=active&includes=Images&limit=100&offset=0", Page(Enumerable.Range(1, 100).Select(i => ListingJson(i))));
            _http.On("state=active&includes=Images&limit=100&offset=100", Page([ListingJson(101)]));
            _http.On("state=sold_out", Page([]));

            var listings = await _client.GetListingsAsync(CancellationToken.None);

            Assert.Equal(101, listings.Count);
            Assert.Equal(3, _http.Requests.Count);
        }

        // ---- Sổ Etsy Payments

        /// <summary>Số tiền sao kê là cent và giữ nguyên dấu.</summary>
        [Fact]
        public async Task Ledger_amounts_are_cents_and_keep_their_sign()
        {
            _http.On("/payment-account/ledger-entries?", Page([
                new { entry_id = 1L, ledger_type = "PROLIST", description = "Etsy Ads", amount = -520, currency = "eur", created_timestamp = Noon(2026, 9, 15) },
                new { entry_id = 2L, ledger_type = "offsite_ads_fee_refund", description = "Refund", amount = 105, currency = "EUR", created_timestamp = Noon(2026, 9, 16) },
            ]));

            var entries = await _client.GetLedgerEntriesAsync(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), CancellationToken.None);

            Assert.Equal(2, entries.Count);
            Assert.Equal((1L, new DateOnly(2026, 9, 15), "PROLIST", "Etsy Ads", -5.20m, "EUR"),
                (entries[0].EntryId, entries[0].Created, entries[0].LedgerType, entries[0].Description, entries[0].Amount, entries[0].Currency));
            Assert.Equal(1.05m, entries[1].Amount);
        }

        /// <summary>Sao kê thiếu created_timestamp thì dùng create_date; thiếu trường vẫn đọc được.</summary>
        [Fact]
        public async Task Ledger_falls_back_to_create_date_and_tolerates_missing_fields()
        {
            _http.On("/payment-account/ledger-entries?", Page([new { entry_id = 3L, create_date = Noon(2026, 9, 2) }]));

            var entry = Assert.Single(await _client.GetLedgerEntriesAsync(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), CancellationToken.None));

            Assert.Equal((new DateOnly(2026, 9, 2), string.Empty, string.Empty, 0m, "USD"), (entry.Created, entry.LedgerType, entry.Description, entry.Amount, entry.Currency));
        }

        /// <summary>Sao kê được hỏi đúng cả khoảng ngày.</summary>
        [Fact]
        public async Task Ledger_is_asked_for_the_whole_range()
        {
            _http.On("/payment-account/ledger-entries?", Page([]));

            await _client.GetLedgerEntriesAsync(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), CancellationToken.None);

            var query = Assert.Single(_http.Requests).RequestUri!.Query;
            Assert.Contains($"min_created={new DateTimeOffset(new DateTime(2026, 9, 1)).ToUnixTimeSeconds()}", query);
            Assert.Contains($"max_created={new DateTimeOffset(new DateTime(2026, 9, 30).AddDays(1).AddTicks(-1)).ToUnixTimeSeconds()}", query);
        }

        /// <summary>
        /// Khoảng dài được đọc theo từng khoảng ≤ 30 ngày mà Etsy chấp nhận (kể cả qua ngày đổi giờ 25/10/2026). Các khoảng
        /// nối tiếp nhau, không hở không chồng; cùng một dòng xuất hiện ở mọi khoảng cũng không bị tính hai lần (các khoảng đọc
        /// song song nên sắp lại theo ngày trước khi kiểm tra).
        /// </summary>
        [Fact]
        public async Task A_long_range_is_read_in_windows_etsy_accepts()
        {
            const long MaxWindowSeconds = 2678400;
            var windows = new List<(long Min, long Max)>();
            _http.On(url => url.Contains("/payment-account/ledger-entries?", StringComparison.Ordinal), request =>
            {
                var query = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query);
                var (min, max) = (long.Parse(query["min_created"]!), long.Parse(query["max_created"]!));
                if (max - min > MaxWindowSeconds)
                {
                    return (HttpStatusCode.BadRequest, "{\"error\":\"Time window between min_created and max_created must be no more than 2678400 seconds (31 days).\"}");
                }
                lock (windows)
                {
                    windows.Add((min, max));
                }
                return (HttpStatusCode.OK, Page([new { entry_id = 7L, ledger_type = "PROLIST", amount = -100, currency = "EUR", created_timestamp = Noon(2026, 9, 15) }]));
            });

            var entries = await _client.GetLedgerEntriesAsync(new DateOnly(2026, 8, 1), new DateOnly(2026, 10, 31), CancellationToken.None);

            Assert.Single(entries);
            Assert.Equal(4, windows.Count);
            windows.Sort();
            Assert.Equal(new DateTimeOffset(new DateTime(2026, 8, 1)).ToUnixTimeSeconds(), windows[0].Min);
            Assert.Equal(new DateTimeOffset(new DateTime(2026, 10, 31).AddDays(1).AddTicks(-1)).ToUnixTimeSeconds(), windows[^1].Max);
            for (var i = 1; i < windows.Count; i++)
            {
                Assert.Equal(windows[i - 1].Max + 1, windows[i].Min);
            }
        }

        // ---- Đơn hàng

        /// <summary>Đơn giữ id sản phẩm của từng dòng; đơn đã hủy bị bỏ.</summary>
        [Fact]
        public async Task Receipts_keep_the_listing_id_of_each_line_and_drop_canceled_orders()
        {
            _http.On("/receipts?", Page([
                new
                {
                    receipt_id = 11L, status = "paid", created_timestamp = Noon(2026, 9, 3), country_iso = "US",
                    grandtotal = new { amount = 2490, divisor = 100, currency_code = "EUR" },
                    transactions = new object[] { new { title = "Lilie", quantity = 2, listing_id = 1500000001L }, new { title = "Gone", quantity = 1, listing_id = (long?)null } },
                },
                new
                {
                    receipt_id = 12L, status = "Canceled", created_timestamp = Noon(2026, 9, 4), country_iso = "US",
                    grandtotal = new { amount = 100, divisor = 100, currency_code = "EUR" },
                    transactions = Array.Empty<object>(),
                },
            ]));

            var receipt = Assert.Single(await _client.GetPaidReceiptsAsync(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), CancellationToken.None));

            Assert.Equal("11", receipt.ReceiptId);
            Assert.Equal([(1500000001L, 2), (0L, 1)], receipt.Items.Select(i => (i.ListingId, i.Quantity)));
        }

        // ---- Lỗi và quyền

        /// <summary>Lỗi 403 thì báo kết nối lại để cấp thêm quyền.</summary>
        [Fact]
        public async Task Forbidden_asks_to_connect_again_for_the_new_permission()
        {
            _http.On("state=active", "{\"error\":\"Missing scope listings_r\"}", HttpStatusCode.Forbidden);

            var error = await Assert.ThrowsAsync<EtsyException>(() => _client.GetListingsAsync(CancellationToken.None));

            Assert.Contains("sản phẩm", error.Message);
            Assert.Contains("Missing scope listings_r", error.Message);
            Assert.Contains("Kết nối Etsy\" lại", error.Message);
            Assert.NotNull(_secrets.Get(ShopId)!.Token);
        }

        /// <summary>Lỗi 401 thì xóa token đã lưu (giữ key của shop).</summary>
        [Fact]
        public async Task Unauthorized_drops_the_saved_token()
        {
            _http.On("/payment-account/ledger-entries?", "{\"error\":\"invalid_token\"}", HttpStatusCode.Unauthorized);

            var error = await Assert.ThrowsAsync<EtsyException>(() =>
                _client.GetLedgerEntriesAsync(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), CancellationToken.None));

            Assert.Contains("hết hạn", error.Message);
            Assert.Null(_secrets.Get(ShopId)!.Token);
            Assert.Equal("key", _secrets.Get(ShopId)!.ApiKey);
        }

        /// <summary>Chưa có token thì không gửi request nào.</summary>
        [Fact]
        public async Task Without_a_token_nothing_is_sent()
        {
            _secrets.Update(ShopId, s => s.Token = null);

            await Assert.ThrowsAsync<EtsyException>(() => _client.GetListingsAsync(CancellationToken.None));

            Assert.Empty(_http.Requests);
        }

        /// <summary>Địa chỉ đăng nhập có xin quyền đọc sản phẩm (listings_r).</summary>
        [Fact]
        public async Task Connecting_asks_for_the_listings_permission()
        {
            _http.On("/openapi-ping", "{\"application_id\":1}");

            var url = await _client.CreateAuthorizeUrlAsync(CancellationToken.None);

            Assert.Contains("scope=transactions_r%20shops_r%20listings_r", url);
        }

        // ---- Tốc độ: đọc song song và nhớ tạm

        /// <summary>
        /// Etsy báo tổng số thì các trang còn lại được đọc song song (250 sản phẩm: trang 100 và 200 hỏi cùng lúc).
        /// </summary>
        [Fact]
        public async Task With_a_total_from_etsy_the_other_pages_are_read_side_by_side()
        {
            var inFlight = 0;
            var maxInFlight = 0;
            _http.On(url => url.Contains("state=active", StringComparison.Ordinal), request =>
            {
                var now = Interlocked.Increment(ref inFlight);
                lock (_http) { maxInFlight = Math.Max(maxInFlight, now); }
                Thread.Sleep(50);
                Interlocked.Decrement(ref inFlight);
                var offset = int.Parse(System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query)["offset"]!);
                var size = Math.Min(100, 250 - offset);
                return (HttpStatusCode.OK, JsonSerializer.Serialize(new { count = 250, results = Enumerable.Range(offset + 1, size).Select(i => ListingJson(i)) }));
            });
            _http.On("state=sold_out", Page([]));

            var listings = await _client.GetListingsAsync(CancellationToken.None);

            Assert.Equal(Enumerable.Range(1, 250).Select(i => (long)i), listings.Select(l => l.ListingId));
            Assert.True(maxInFlight >= 2, $"pages were read one at a time (max {maxInFlight})");
        }

        /// <summary>Sản phẩm được giữ tạm cho đến khi bấm "Làm mới".</summary>
        [Fact]
        public async Task Listings_are_kept_until_refresh()
        {
            _http.On("state=active", Page([ListingJson(1)]));
            _http.On("state=sold_out", Page([]));

            await _client.GetListingsAsync(CancellationToken.None);
            await _client.GetListingsAsync(CancellationToken.None);
            Assert.Equal(2, _http.Requests.Count);

            _client.InvalidateCache();
            await _client.GetListingsAsync(CancellationToken.None);
            Assert.Equal(4, _http.Requests.Count);
        }

        /// <summary>
        /// Khoảng sao kê đã qua được giữ lâu, khoảng có hôm nay chỉ giữ ngắn (vẫn giữ 1 phút để mở trang hai lần liền không hỏi
        /// lại). Hôm nay là 24/10/2026: tháng 9 đã hết, tháng 10 chưa.
        /// </summary>
        [Fact]
        public async Task Past_ledger_windows_are_kept_and_the_window_with_today_only_briefly()
        {
            _http.On("/payment-account/ledger-entries?", Page([]));

            await _client.GetLedgerEntriesAsync(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), CancellationToken.None);
            await _client.GetLedgerEntriesAsync(new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30), CancellationToken.None);
            Assert.Single(_http.Requests);

            await _client.GetLedgerEntriesAsync(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 24), CancellationToken.None);
            await _client.GetLedgerEntriesAsync(new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 24), CancellationToken.None);
            Assert.Equal(2, _http.Requests.Count);
        }

        /// <summary>Đơn của khoảng dài cũng đọc theo từng khoảng (181 ngày → 7 khoảng ≤ 30 ngày).</summary>
        [Fact]
        public async Task Receipts_of_a_long_range_are_read_in_windows()
        {
            var windows = new List<string>();
            _http.On(url => url.Contains("/receipts?", StringComparison.Ordinal), request =>
            {
                lock (windows)
                {
                    windows.Add(request.RequestUri!.Query);
                }
                return (HttpStatusCode.OK, Page([]));
            });

            await _client.GetPaidReceiptsAsync(new DateOnly(2026, 1, 1), new DateOnly(2026, 6, 30), CancellationToken.None);

            Assert.Equal(7, windows.Count);
        }
    }
}
