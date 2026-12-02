// Giữ Etsy client của từng shop và chuyển lượt đăng nhập Etsy gọi về cho đúng shop.
using System.Collections.Concurrent;
using System.Globalization;
using Fin.Infrastructure.Finance.Exceptions;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Microsoft.Extensions.Options;

namespace Fin.Infrastructure.Finance.External
{
    /// <summary>
    /// Cài đặt IEtsyClients (dùng chung cả app): mỗi shop một EtsyClient, giữ lại để dùng chung dữ liệu giữ tạm, kết quả
    /// kiểm tra key và các lượt đăng nhập đang chờ.
    /// </summary>
    public sealed class EtsyClients : IEtsyClients
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IOptionsMonitor<EtsyOptions> _options;
        private readonly IEtsyShopSecretStore _secrets;
        private readonly TimeProvider _timeProvider;
        private readonly ConcurrentDictionary<long, EtsyClient> _clients = new();

        /// <summary>Nhận HttpClient factory, cấu hình Etsy chung, nơi lưu key / token và đồng hồ.</summary>
        public EtsyClients(IHttpClientFactory httpClientFactory, IOptionsMonitor<EtsyOptions> options, IEtsyShopSecretStore secrets, TimeProvider timeProvider)
        {
            _httpClientFactory = httpClientFactory;
            _options = options;
            _secrets = secrets;
            _timeProvider = timeProvider;
        }

        /// <summary>Etsy client của shop; chưa có thì tạo.</summary>
        public IEtsyClient For(long shopId) =>
            _clients.GetOrAdd(shopId, id => new EtsyClient(id, _httpClientFactory, _options, _secrets, _timeProvider));

        /// <summary>Các shop có trong file key mà đã sẵn sàng gọi API.</summary>
        public IReadOnlyList<long> ReadyShopIds() => _secrets.ShopIds().Where(id => For(id).IsReady).ToList();

        /// <summary>
        /// State do EtsyClient tạo có dạng "id shop.chuỗi ngẫu nhiên": tách id shop ra rồi giao cho client của shop đó.
        /// State không đúng dạng thì báo phiên không hợp lệ.
        /// </summary>
        public async Task<long> CompleteAuthorizationAsync(string code, string state, CancellationToken cancellationToken)
        {
            var shopId = ShopIdOf(state)
                ?? throw new EtsyException("Phiên kết nối Etsy không hợp lệ hoặc đã hết hạn. Hãy bấm Kết nối lại.");
            await For(shopId).CompleteAuthorizationAsync(code, state, cancellationToken);
            return shopId;
        }

        /// <summary>Xóa dữ liệu giữ tạm, bỏ client và xóa key / token của shop.</summary>
        public void Forget(long shopId)
        {
            if (_clients.TryRemove(shopId, out var client))
            {
                client.InvalidateCache();
            }
            _secrets.Remove(shopId);
        }

        /// <summary>Xóa dữ liệu giữ tạm của mọi client đã tạo.</summary>
        public void InvalidateAll()
        {
            foreach (var client in _clients.Values)
            {
                client.InvalidateCache();
            }
        }

        /// <summary>Id shop ở đầu state ("12.abc" → 12); sai dạng thì null.</summary>
        public static long? ShopIdOf(string state)
        {
            var dot = state.IndexOf('.');
            return dot > 0 && long.TryParse(state.AsSpan(0, dot), NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
        }
    }
}
