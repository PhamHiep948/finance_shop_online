// Gọi Etsy Open API v3 cho một shop: đăng nhập OAuth (PKCE), lấy đơn hàng, sản phẩm và sao kê Etsy Payments.
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;
using Fin.Infrastructure.Finance.Options;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.External
{
    /// <summary>
    /// Cài đặt IEtsyClient cho một shop trong app (mỗi shop một đối tượng, tạo bởi EtsyClients). Key và token đăng nhập
    /// của shop lưu trong file etsy.shops.json; dữ liệu đọc về được giữ tạm trong bộ nhớ để xem lại nhanh; số request
    /// chạy song song bị giới hạn để không vượt hạn mức của Etsy.
    /// </summary>
    public sealed class EtsyClient : IEtsyClient
    {
        private const string AuthorizeEndpoint = "https://www.etsy.com/oauth/connect";
        private const string TokenEndpoint = "https://api.etsy.com/v3/public/oauth/token";
        private const string ApiBase = "https://openapi.etsy.com/v3/application";
        /// <summary>Nơi người dùng điền key, nhắc trong câu báo lỗi.</summary>
        private const string KeysPlace = "hộp \"Quản lý shop\"";
        private const int PageSize = 100;
        /// <summary>
        /// Quyền xin khi đăng nhập: listings_r để đọc lượt xem / yêu thích; transactions_r gồm cả sao kê Etsy Payments (phí, quảng cáo).
        /// </summary>
        private const string Scopes = "transactions_r shops_r listings_r";
        /// <summary>Số tiền trong sao kê Etsy Payments là số nguyên theo đơn vị nhỏ nhất (cent).</summary>
        private const decimal LedgerDivisor = 100m;
        /// <summary>
        /// Etsy chỉ nhận khoảng min_created..max_created của sao kê tối đa 31 ngày (2 678 400 giây); dùng 30 ngày để khoảng
        /// có ngày đổi giờ mùa hè (thêm 1 giờ) vẫn dưới giới hạn. Đơn hàng cũng đọc theo cùng các khoảng này để đọc song
        /// song và giữ tạm từng khoảng.
        /// </summary>
        private const int WindowDays = 30;
        /// <summary>Etsy cho khoảng 10 request / giây; chạy vài request một lúc vẫn nhanh mà không chạm giới hạn.</summary>
        private const int MaxParallelRequests = 4;
        private static readonly string[] ListingStates = ["active", "sold_out"];
        /// <summary>
        /// Thời gian giữ tạm: các ngày đã qua gần như không đổi (trừ hoàn tiền muộn) nên giữ lâu; khoảng có hôm nay chỉ giữ
        /// rất ngắn để đồng bộ đơn luôn mới.
        /// </summary>
        private static readonly TimeSpan ListingsTtl = TimeSpan.FromMinutes(10);
        private static readonly TimeSpan PastLedgerTtl = TimeSpan.FromHours(6);
        private static readonly TimeSpan PastReceiptsTtl = TimeSpan.FromMinutes(30);
        private static readonly TimeSpan CurrentWindowTtl = TimeSpan.FromMinutes(1);

        private readonly long _shopId;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptionsMonitor<EtsyOptions> _options;
        private readonly IEtsyShopSecretStore _secrets;
        private readonly TimeProvider _timeProvider;
        private readonly SemaphoreSlim _tokenLock = new(1, 1);
        private readonly SemaphoreSlim _requestGate = new(MaxParallelRequests, MaxParallelRequests);
        private readonly Dictionary<string, (DateTime Until, object Value)> _cache = [];
        /// <summary>state → code_verifier của các lượt đăng nhập PKCE đang chờ Etsy gọi lại.</summary>
        private readonly Dictionary<string, string> _pendingAuthorizations = [];
        /// <summary>
        /// Kết quả kiểm tra key gần nhất: key đúng thì nhớ luôn; key bị từ chối thì sau 30 giây kiểm tra lại để nhận key vừa sửa.
        /// </summary>
        private (string Key, string? Error, DateTime CheckedAt)? _keyCheck;

        /// <summary>
        /// Nhận id shop trong app, HttpClient factory, cấu hình Etsy chung (địa chỉ quay về, % VAT…), nơi lưu key / token
        /// và đồng hồ.
        /// </summary>
        public EtsyClient(long shopId, IHttpClientFactory httpClientFactory, IOptionsMonitor<EtsyOptions> options, IEtsyShopSecretStore secrets, TimeProvider timeProvider)
        {
            _shopId = shopId;
            _httpClientFactory = httpClientFactory;
            _options = options;
            _secrets = secrets;
            _timeProvider = timeProvider;
        }

        /// <summary>Sẵn sàng gọi API: đã điền key và đã có token.</summary>
        public bool IsReady => HasKeys && Secrets.Token is not null;

        /// <summary>Cấu hình Etsy chung hiện tại (đọc lại mỗi lần để nhận thay đổi trong file cấu hình).</summary>
        private EtsyOptions Settings => _options.CurrentValue;

        /// <summary>Key / token hiện tại của shop (đọc lại mỗi lần để nhận key vừa sửa trên giao diện).</summary>
        private EtsyShopSecrets Secrets => _secrets.Get(_shopId) ?? new EtsyShopSecrets();

        /// <summary>Đã điền ApiKey và SharedSecret.</summary>
        private bool HasKeys
        {
            get
            {
                var secrets = Secrets;
                return !string.IsNullOrWhiteSpace(secrets.ApiKey) && !string.IsNullOrWhiteSpace(secrets.SharedSecret);
            }
        }

        /// <summary>ApiKey (Keystring) của shop, bỏ khoảng trắng.</summary>
        private string ApiKey => Secrets.ApiKey.Trim();

        /// <summary>Giá trị header x-api-key: "ApiKey:SharedSecret".</summary>
        private string ApiKeyHeader
        {
            get
            {
                var secrets = Secrets;
                return $"{secrets.ApiKey.Trim()}:{secrets.SharedSecret.Trim()}";
            }
        }

        /// <summary>Giờ UTC hiện tại (qua TimeProvider để test thay được).</summary>
        private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

        /// <summary>Trạng thái: có key không, key có bị Etsy từ chối không, đã kết nối chưa, shop id.</summary>
        public async Task<EtsyConnectionStatus> GetStatusAsync(CancellationToken cancellationToken)
        {
            var keyError = HasKeys ? await CheckKeysAsync(cancellationToken) : null;
            var secrets = Secrets;
            var shopId = string.IsNullOrWhiteSpace(secrets.EtsyShopId) ? secrets.Token?.ShopId ?? string.Empty : secrets.EtsyShopId.Trim();
            return new EtsyConnectionStatus(HasKeys, keyError, secrets.Token is not null, shopId, Settings.RedirectUri);
        }

        /// <summary>
        /// Tạo địa chỉ đăng nhập Etsy theo OAuth PKCE: kiểm tra key → sinh code_verifier, code_challenge (SHA-256) và state
        /// ngẫu nhiên → nhớ state → ghép địa chỉ trang đăng nhập với các tham số. State bắt đầu bằng "id shop." để khi
        /// Etsy gọi về biết lượt đăng nhập thuộc shop nào (xem EtsyClients.ShopIdOf).
        /// </summary>
        public async Task<string> CreateAuthorizeUrlAsync(CancellationToken cancellationToken)
        {
            EnsureKeys();
            if (await CheckKeysAsync(cancellationToken) is { } keyError)
            {
                throw new EtsyException(keyError);
            }

            var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
            var challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
            var state = _shopId.ToString(CultureInfo.InvariantCulture) + "." + Base64Url(RandomNumberGenerator.GetBytes(16));
            lock (_pendingAuthorizations)
            {
                _pendingAuthorizations[state] = verifier;
            }

            var query = new Dictionary<string, string>
            {
                ["response_type"] = "code",
                ["redirect_uri"] = Settings.RedirectUri,
                ["scope"] = Scopes,
                ["client_id"] = ApiKey,
                ["state"] = state,
                ["code_challenge"] = challenge,
                ["code_challenge_method"] = "S256",
            };
            return AuthorizeEndpoint + "?" + string.Join("&", query.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        }

        /// <summary>
        /// Etsy gọi lại sau khi người dùng đồng ý: lấy code_verifier theo state (không có thì phiên hết hạn) → đổi code lấy
        /// token và lưu file → xóa dữ liệu giữ tạm → chưa điền mã shop Etsy thì tự tìm shop của tài khoản.
        /// </summary>
        public async Task CompleteAuthorizationAsync(string code, string state, CancellationToken cancellationToken)
        {
            string? verifier;
            lock (_pendingAuthorizations)
            {
                _pendingAuthorizations.Remove(state, out verifier);
            }
            if (verifier is null)
            {
                throw new EtsyException("Phiên kết nối Etsy không hợp lệ hoặc đã hết hạn. Hãy bấm Kết nối lại.");
            }

            var token = await RequestTokenAsync(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = ApiKey,
                ["redirect_uri"] = Settings.RedirectUri,
                ["code"] = code,
                ["code_verifier"] = verifier,
            }, null, cancellationToken);

            InvalidateCache();
            if (string.IsNullOrWhiteSpace(Secrets.EtsyShopId))
            {
                await DetectShopIdAsync(token, cancellationToken);
            }
        }

        /// <summary>Ngắt kết nối: xóa dữ liệu giữ tạm và token đã lưu của shop (giữ key).</summary>
        public void Disconnect()
        {
            InvalidateCache();
            if (Secrets.Token is not null)
            {
                _secrets.Update(_shopId, s => s.Token = null);
            }
        }

        /// <summary>Xóa toàn bộ dữ liệu đang giữ tạm (nút "Làm mới").</summary>
        public void InvalidateCache()
        {
            lock (_cache)
            {
                _cache.Clear();
            }
        }

        /// <summary>
        /// Đơn đã thanh toán trong khoảng ngày: chia thành các khoảng 30 ngày, đọc song song (mỗi khoảng giữ tạm riêng), bỏ
        /// đơn đã hủy hoặc đã hoàn toàn bộ (không còn là doanh thu), gộp lại và bỏ đơn trùng.
        /// </summary>
        public async Task<IReadOnlyList<EtsyReceipt>> GetPaidReceiptsAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            var windows = await Task.WhenAll(Windows(from, to).Select(w => CachedAsync($"receipts:{w.Start}:{w.End}",
                w.End < Today ? PastReceiptsTtl : CurrentWindowTtl,
                async () =>
                {
                    var (min, max) = UnixRange(w.Start, w.End);
                    var items = await ReadAllAsync("đơn",
                        (shopId, offset) => $"{ApiBase}/shops/{shopId}/receipts?min_created={min}&max_created={max}&was_paid=true&was_canceled=false&limit={PageSize}&offset={offset}",
                        cancellationToken);
                    return items
                        .Where(r => (r.TryGetProperty("status", out var st) ? st.GetString()?.ToLowerInvariant() : null) is not ("canceled" or "fully refunded"))
                        .Select(MapReceipt)
                        .ToList();
                })));
            return windows.SelectMany(w => w).DistinctBy(r => r.ReceiptId).ToList();
        }

        /// <summary>Sản phẩm đang bán và đã hết hàng (kèm ảnh), giữ tạm 10 phút.</summary>
        public Task<IReadOnlyList<EtsyListing>> GetListingsAsync(CancellationToken cancellationToken) =>
            CachedAsync<IReadOnlyList<EtsyListing>>("listings", ListingsTtl, async () =>
            {
                var states = await Task.WhenAll(ListingStates.Select(state => ReadAllAsync("sản phẩm",
                    (shopId, offset) => $"{ApiBase}/shops/{shopId}/listings?state={state}&includes=Images&limit={PageSize}&offset={offset}",
                    cancellationToken)));
                return states.SelectMany(items => items).Select(MapListing).ToList();
            });

        /// <summary>
        /// Sao kê Etsy Payments trong khoảng ngày. Etsy không nhận khoảng dài hơn 31 ngày nên đọc từng khoảng 30 ngày
        /// song song rồi gộp, bỏ dòng trùng.
        /// </summary>
        public async Task<IReadOnlyList<EtsyLedgerEntry>> GetLedgerEntriesAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
        {
            var windows = await Task.WhenAll(Windows(from, to).Select(w => CachedAsync($"ledger:{w.Start}:{w.End}",
                w.End < Today ? PastLedgerTtl : CurrentWindowTtl,
                async () =>
                {
                    var (min, max) = UnixRange(w.Start, w.End);
                    var items = await ReadAllAsync("sổ thu chi Etsy Payments",
                        (shopId, offset) => $"{ApiBase}/shops/{shopId}/payment-account/ledger-entries?min_created={min}&max_created={max}&limit={PageSize}&offset={offset}",
                        cancellationToken);
                    return items.Select(MapLedgerEntry).ToList();
                })));
            return windows.SelectMany(w => w).DistinctBy(e => e.EntryId).ToList();
        }

        /// <summary>Ngày hôm nay theo giờ máy.</summary>
        private DateOnly Today => DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);

        /// <summary>Chia from..to thành các khoảng liên tiếp, mỗi khoảng tối đa WindowDays ngày.</summary>
        private static IEnumerable<(DateOnly Start, DateOnly End)> Windows(DateOnly from, DateOnly to)
        {
            for (var start = from; start <= to; start = start.AddDays(WindowDays))
            {
                var end = start.AddDays(WindowDays - 1);
                yield return (start, end < to ? end : to);
            }
        }

        /// <summary>Lấy từ bộ nhớ tạm nếu còn hạn; không thì chạy `load`, lưu lại với hạn `ttl` rồi trả về.</summary>
        private async Task<T> CachedAsync<T>(string key, TimeSpan ttl, Func<Task<T>> load)
        {
            lock (_cache)
            {
                if (_cache.TryGetValue(key, out var hit) && hit.Until > UtcNow)
                {
                    return (T)hit.Value;
                }
            }
            var value = await load();
            lock (_cache)
            {
                _cache[key] = (UtcNow + ttl, value!);
            }
            return value;
        }

        /// <summary>Đổi khoảng ngày thành giây Unix: từ đầu ngày `from` đến cuối ngày `to`.</summary>
        private static (long Min, long Max) UnixRange(DateOnly from, DateOnly to) =>
            (new DateTimeOffset(from.ToDateTime(TimeOnly.MinValue)).ToUnixTimeSeconds(),
             new DateTimeOffset(to.ToDateTime(TimeOnly.MaxValue)).ToUnixTimeSeconds());

        /// <summary>
        /// Đọc mọi trang của một danh sách thuộc shop, đúng thứ tự (`what` là tên dữ liệu dùng trong câu báo lỗi).
        /// Luồng: lấy token và shop id → đọc trang đầu (Etsy cho biết tổng số) → đọc song song các trang còn lại → nếu
        /// Etsy không cho tổng hoặc có thêm dòng trong lúc đọc thì đọc tiếp cho đến khi gặp trang chưa đầy.
        /// </summary>
        private async Task<List<JsonElement>> ReadAllAsync(string what, Func<string, int, string> url, CancellationToken cancellationToken)
        {
            EnsureKeys();
            var token = await GetTokenAsync(cancellationToken);
            var manualShopId = Secrets.EtsyShopId.Trim();
            var shopId = manualShopId.Length > 0 ? manualShopId : token.ShopId ?? await DetectShopIdAsync(token, cancellationToken);
            using var client = CreateApiClient(token.AccessToken);
            var shop = Uri.EscapeDataString(shopId);

            var (items, total) = await ReadPageAsync(client, url(shop, 0), shopId, what, cancellationToken);
            var last = items.Count;
            var offset = PageSize;
            if (last == PageSize && total > PageSize)
            {
                var offsets = Enumerable.Range(1, (total - 1) / PageSize).Select(i => i * PageSize).ToList();
                var pages = await Task.WhenAll(offsets.Select(o => ReadPageAsync(client, url(shop, o), shopId, what, cancellationToken)));
                foreach (var page in pages)
                {
                    items.AddRange(page.Items);
                }
                last = pages[^1].Items.Count;
                offset = (offsets[^1]) + PageSize;
            }
            while (last == PageSize)
            {
                var page = await ReadPageAsync(client, url(shop, offset), shopId, what, cancellationToken);
                items.AddRange(page.Items);
                last = page.Items.Count;
                offset += PageSize;
            }
            return items;
        }

        /// <summary>
        /// Đọc một trang (chờ lượt trong giới hạn request song song): lỗi HTTP thì đổi thành EtsyException; trả về các dòng
        /// và tổng số Etsy báo.
        /// </summary>
        private async Task<(List<JsonElement> Items, int Total)> ReadPageAsync(HttpClient client, string url, string shopId, string what, CancellationToken cancellationToken)
        {
            await _requestGate.WaitAsync(cancellationToken);
            try
            {
                using var response = await client.GetAsync(url, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    throw ApiError(response.StatusCode, body, shopId, what);
                }

                using var doc = JsonDocument.Parse(body);
                var total = doc.RootElement.TryGetProperty("count", out var count) && count.ValueKind == JsonValueKind.Number ? count.GetInt32() : 0;
                return (doc.RootElement.GetProperty("results").EnumerateArray().Select(e => e.Clone()).ToList(), total);
            }
            finally
            {
                _requestGate.Release();
            }
        }

        /// <summary>
        /// Đổi lỗi HTTP của Etsy thành câu báo dễ hiểu. 401 = token hết hạn / bị thu hồi: ngắt kết nối và yêu cầu kết nối
        /// lại. 403 = thiếu quyền (token cấp trước khi thêm listings_r thì kết nối lại sẽ có thêm quyền) hoặc sai tài khoản /
        /// mã shop Etsy. Lỗi khác báo kèm mã và nội dung lỗi.
        /// </summary>
        private EtsyException ApiError(HttpStatusCode status, string body, string shopId, string what)
        {
            if (status == HttpStatusCode.Unauthorized)
            {
                Disconnect();
                return new EtsyException("Phiên đăng nhập Etsy đã hết hạn hoặc bị thu hồi. Hãy bấm \"Kết nối Etsy\" lại.");
            }
            if (status == HttpStatusCode.Forbidden)
            {
                return new EtsyException($"Etsy không cho đọc {what} của shop {shopId}: {EtsyError(body).TrimEnd('.')}. "
                    + "Nếu đã kết nối Etsy từ trước, hãy bấm \"Kết nối Etsy\" lại một lần để cấp thêm quyền. "
                    + $"Kiểm tra cả việc đăng nhập đúng tài khoản chủ shop, và mã shop Etsy trong {KeysPlace} (nếu có điền) là đúng.");
            }
            return new EtsyException($"Etsy API lỗi ({(int)status}): {EtsyError(body)}");
        }

        /// <summary>Đổi JSON sản phẩm của Etsy thành EtsyListing (ảnh nhỏ đầu tiên, giá và loại tiền).</summary>
        private static EtsyListing MapListing(JsonElement listing)
        {
            string? image = null;
            if (listing.TryGetProperty("images", out var images) && images.ValueKind == JsonValueKind.Array && images.GetArrayLength() > 0
                && images[0].TryGetProperty("url_170x135", out var thumb))
            {
                image = thumb.GetString();
            }
            var currency = listing.TryGetProperty("price", out var price) && price.ValueKind == JsonValueKind.Object
                && price.TryGetProperty("currency_code", out var code)
                ? code.GetString() ?? "USD"
                : "USD";

            return new EtsyListing(
                listing.GetProperty("listing_id").GetInt64(),
                Text(listing, "title"),
                Text(listing, "state"),
                Text(listing, "url"),
                image,
                Int(listing, "views"),
                Int(listing, "num_favorers"),
                Int(listing, "quantity"),
                Money(listing, "price"),
                currency.ToUpperInvariant());
        }

        /// <summary>
        /// Đổi JSON một dòng sao kê thành EtsyLedgerEntry: ngày theo giờ máy, số tiền từ cent sang đơn vị tiền.
        /// </summary>
        private static EtsyLedgerEntry MapLedgerEntry(JsonElement entry)
        {
            var created = entry.TryGetProperty("created_timestamp", out var ts) && ts.ValueKind == JsonValueKind.Number
                ? ts.GetInt64()
                : entry.GetProperty("create_date").GetInt64();
            var amount = entry.TryGetProperty("amount", out var a) && a.ValueKind == JsonValueKind.Number ? a.GetDecimal() / LedgerDivisor : 0;
            var currency = Text(entry, "currency");
            return new EtsyLedgerEntry(
                entry.GetProperty("entry_id").GetInt64(),
                DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(created).LocalDateTime),
                Text(entry, "ledger_type"),
                Text(entry, "description"),
                amount,
                string.IsNullOrEmpty(currency) ? "USD" : currency.ToUpperInvariant());
        }

        /// <summary>Lấy chuỗi của thuộc tính JSON; không có thì chuỗi rỗng.</summary>
        private static string Text(JsonElement parent, string name) =>
            parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()! : string.Empty;

        /// <summary>Lấy số nguyên của thuộc tính JSON; không có thì 0.</summary>
        private static int Int(JsonElement parent, string name) =>
            parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : 0;

        /// <summary>
        /// Đổi JSON đơn của Etsy thành EtsyReceipt: loại tiền, các dòng sản phẩm, ngày theo giờ máy, tổng tiền đã hoàn,
        /// thuế = thuế bán hàng + VAT.
        /// </summary>
        private static EtsyReceipt MapReceipt(JsonElement receipt)
        {
            var currency = receipt.TryGetProperty("grandtotal", out var grandTotal) && grandTotal.TryGetProperty("currency_code", out var code)
                ? code.GetString() ?? "USD"
                : "USD";
            var items = receipt.TryGetProperty("transactions", out var transactions)
                ? transactions.EnumerateArray()
                    .Select(t => new EtsyReceiptItem(
                        t.GetProperty("title").GetString() ?? string.Empty,
                        t.TryGetProperty("quantity", out var q) ? q.GetInt32() : 1,
                        t.TryGetProperty("listing_id", out var l) && l.ValueKind == JsonValueKind.Number ? l.GetInt64() : 0,
                        Money(t, "price")))
                    .ToList()
                : [];
            var created = DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(receipt.GetProperty("created_timestamp").GetInt64()).LocalDateTime);
            var refunded = receipt.TryGetProperty("refunds", out var refunds) && refunds.ValueKind == JsonValueKind.Array
                ? refunds.EnumerateArray().Sum(x => Money(x, "amount"))
                : 0;

            return new EtsyReceipt(
                receipt.GetProperty("receipt_id").GetInt64().ToString(CultureInfo.InvariantCulture),
                created,
                currency,
                items,
                Money(receipt, "total_price"),
                Money(receipt, "discount_amt"),
                Money(receipt, "subtotal"),
                Money(receipt, "total_shipping_cost"),
                Money(receipt, "total_tax_cost") + Money(receipt, "total_vat_cost"),
                receipt.TryGetProperty("country_iso", out var country) ? country.GetString() ?? string.Empty : string.Empty,
                refunded);
        }

        /// <summary>Đọc số tiền Etsy dạng { amount, divisor } thành số thập phân; không có thì 0.</summary>
        private static decimal Money(JsonElement parent, string name)
        {
            if (!parent.TryGetProperty(name, out var money) || money.ValueKind != JsonValueKind.Object)
            {
                return 0;
            }
            var divisor = money.GetProperty("divisor").GetDecimal();
            return divisor == 0 ? 0 : money.GetProperty("amount").GetDecimal() / divisor;
        }

        /// <summary>Chưa điền ApiKey / SharedSecret thì báo lỗi.</summary>
        private void EnsureKeys()
        {
            if (!HasKeys)
            {
                throw new EtsyException($"Chưa điền ApiKey và SharedSecret của shop trong {KeysPlace}.");
            }
        }

        /// <summary>
        /// Kiểm tra key bằng cách gọi openapi-ping của Etsy; trả về câu báo lỗi hoặc null nếu key đúng (dùng kết quả nhớ
        /// nếu còn hiệu lực). Mất mạng thì báo không kết nối được nhưng không kết luận key sai và không nhớ kết quả.
        /// </summary>
        private async Task<string?> CheckKeysAsync(CancellationToken cancellationToken)
        {
            var key = ApiKeyHeader;
            if (_keyCheck is { } cached && cached.Key == key && (cached.Error is null || UtcNow - cached.CheckedAt < TimeSpan.FromSeconds(30)))
            {
                return cached.Error;
            }

            string? error = null;
            try
            {
                using var client = _httpClientFactory.CreateClient();
                client.Timeout = TimeSpan.FromSeconds(10);
                client.DefaultRequestHeaders.Add("x-api-key", key);
                using var response = await client.GetAsync($"{ApiBase}/openapi-ping", cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);
                    error = (int)response.StatusCode is 401 or 403
                        ? "Etsy từ chối ApiKey / SharedSecret. Kiểm tra: (1) app trên etsy.com/developers/your-apps đã được duyệt (không còn Pending), "
                          + "(2) copy lại đúng Keystring và Shared Secret. Etsy trả lời: " + EtsyError(body)
                        : $"Etsy API lỗi ({(int)response.StatusCode}): {EtsyError(body)}";
                }
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
            {
                return "Không kết nối được tới Etsy (kiểm tra Internet).";
            }

            _keyCheck = (key, error, UtcNow);
            return error;
        }

        /// <summary>
        /// Gọi Etsy lấy token (bằng code hoặc refresh token) rồi lưu vào file của shop; hết hạn sớm hơn 60 giây cho an toàn. Refresh
        /// token hết hạn / bị thu hồi thì không cứu được: ngắt kết nối để giao diện yêu cầu kết nối lại.
        /// </summary>
        private async Task<EtsyToken> RequestTokenAsync(Dictionary<string, string> form, string? shopId, CancellationToken cancellationToken)
        {
            using var client = _httpClientFactory.CreateClient();
            using var content = new FormUrlEncodedContent(form);
            using var response = await client.PostAsync(TokenEndpoint, content, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                if (form["grant_type"] == "refresh_token")
                {
                    Disconnect();
                }
                throw new EtsyException($"Etsy từ chối cấp token ({(int)response.StatusCode}): {EtsyError(body)}. Hãy bấm \"Kết nối Etsy\" lại.");
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var token = new EtsyToken(
                root.GetProperty("access_token").GetString()!,
                root.GetProperty("refresh_token").GetString()!,
                UtcNow.AddSeconds(root.GetProperty("expires_in").GetInt32() - 60),
                shopId);
            _secrets.Update(_shopId, s => s.Token = token);
            return token;
        }

        /// <summary>
        /// Lấy token còn hạn (mỗi lúc chỉ một luồng): chưa kết nối thì báo lỗi; hết hạn thì dùng refresh token xin token mới.
        /// </summary>
        private async Task<EtsyToken> GetTokenAsync(CancellationToken cancellationToken)
        {
            await _tokenLock.WaitAsync(cancellationToken);
            try
            {
                var token = Secrets.Token
                    ?? throw new EtsyException("Chưa kết nối tài khoản Etsy. Bấm \"Kết nối Etsy\" để đăng nhập.");
                if (token.ExpiresAt > UtcNow)
                {
                    return token;
                }

                return await RequestTokenAsync(new Dictionary<string, string>
                {
                    ["grant_type"] = "refresh_token",
                    ["client_id"] = ApiKey,
                    ["refresh_token"] = token.RefreshToken,
                }, token.ShopId, cancellationToken);
            }
            finally
            {
                _tokenLock.Release();
            }
        }

        /// <summary>Tạo HttpClient có sẵn header x-api-key và Bearer token.</summary>
        private HttpClient CreateApiClient(string accessToken)
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("x-api-key", ApiKeyHeader);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            return client;
        }

        /// <summary>Hỏi Etsy shop của tài khoản đang đăng nhập (users/me), lưu mã shop vào token của shop rồi trả về.</summary>
        private async Task<string> DetectShopIdAsync(EtsyToken token, CancellationToken cancellationToken)
        {
            using var client = CreateApiClient(token.AccessToken);
            using var response = await client.GetAsync($"{ApiBase}/users/me", cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new EtsyException($"Không lấy được shop của tài khoản Etsy ({(int)response.StatusCode}): {EtsyError(body)}");
            }

            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("shop_id", out var id) || id.ValueKind != JsonValueKind.Number)
            {
                throw new EtsyException("Tài khoản Etsy này chưa có shop. Hãy đăng nhập đúng tài khoản chủ shop.");
            }

            var shopId = id.GetInt64().ToString(CultureInfo.InvariantCulture);
            await _tokenLock.WaitAsync(cancellationToken);
            try
            {
                _secrets.Update(_shopId, s => s.Token = (s.Token ?? token) with { ShopId = shopId });
            }
            finally
            {
                _tokenLock.Release();
            }
            return shopId;
        }

        /// <summary>
        /// Lấy câu lỗi trong JSON Etsy trả về; không phải JSON (trang lỗi HTML, thông báo proxy) thì hiện thẳng nội dung,
        /// cắt còn 300 ký tự.
        /// </summary>
        private static string EtsyError(string body)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
                {
                    return error.GetString()!;
                }
            }
            catch (JsonException)
            {
            }
            return body.Length > 300 ? body[..300] : body;
        }

        /// <summary>Mã hóa base64 dạng an toàn cho địa chỉ web (bỏ "=", đổi "+" "/" thành "-" "_").</summary>
        private static string Base64Url(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
