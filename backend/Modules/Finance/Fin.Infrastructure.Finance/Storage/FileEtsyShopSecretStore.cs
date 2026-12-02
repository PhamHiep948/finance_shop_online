// Lưu key và token Etsy của từng shop vào file JSON (etsy.shops.json), không đưa lên git.
using System.Globalization;
using System.Text.Json;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;

namespace Fin.Infrastructure.Finance.Storage
{
    /// <summary>
    /// File dạng { "id shop": { ApiKey, SharedSecret, EtsyShopId, Token } }. Đọc file một lần rồi giữ trong bộ nhớ, mỗi
    /// lần sửa thì ghi lại cả file; có khóa để không đọc / ghi chồng nhau.
    /// </summary>
    public sealed class FileEtsyShopSecretStore : IEtsyShopSecretStore
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        private readonly FinanceStoragePaths _paths;
        private readonly Lock _gate = new();
        private Dictionary<long, EtsyShopSecrets>? _shops;

        /// <summary>Nhận đường dẫn các file lưu trữ.</summary>
        public FileEtsyShopSecretStore(FinanceStoragePaths paths)
        {
            _paths = paths;
        }

        /// <summary>Đã có file etsy.shops.json chưa.</summary>
        public bool FileExists => File.Exists(_paths.EtsyShopsFile);

        /// <summary>Id các shop có trong file.</summary>
        public IReadOnlyList<long> ShopIds()
        {
            lock (_gate)
            {
                return Shops.Keys.Order().ToList();
            }
        }

        /// <summary>Bản sao key / token của shop; không có thì null.</summary>
        public EtsyShopSecrets? Get(long shopId)
        {
            lock (_gate)
            {
                return Shops.TryGetValue(shopId, out var secrets) ? secrets.Clone() : null;
            }
        }

        /// <summary>Sửa trên bản sao (chưa có thì bản trống), thay vào bộ nhớ rồi ghi file.</summary>
        public void Update(long shopId, Action<EtsyShopSecrets> change)
        {
            lock (_gate)
            {
                var secrets = Shops.TryGetValue(shopId, out var current) ? current.Clone() : new EtsyShopSecrets();
                change(secrets);
                Shops[shopId] = secrets;
                Write();
            }
        }

        /// <summary>Bỏ shop khỏi bộ nhớ và ghi file.</summary>
        public void Remove(long shopId)
        {
            lock (_gate)
            {
                if (Shops.Remove(shopId))
                {
                    Write();
                }
            }
        }

        /// <summary>
        /// Dữ liệu trong bộ nhớ, đọc từ file ở lần dùng đầu tiên. Chưa có file hoặc file hỏng thì bắt đầu trống (người dùng
        /// điền lại key), không làm sập API.
        /// </summary>
        private Dictionary<long, EtsyShopSecrets> Shops => _shops ??= Read();

        /// <summary>Đọc file; khóa không phải số thì bỏ qua.</summary>
        private Dictionary<long, EtsyShopSecrets> Read()
        {
            try
            {
                if (!File.Exists(_paths.EtsyShopsFile))
                {
                    return [];
                }
                var raw = JsonSerializer.Deserialize<Dictionary<string, EtsyShopSecrets>>(File.ReadAllText(_paths.EtsyShopsFile)) ?? [];
                return raw
                    .Where(p => long.TryParse(p.Key, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                    .ToDictionary(p => long.Parse(p.Key, CultureInfo.InvariantCulture), p => p.Value);
            }
            catch (Exception e) when (e is IOException or JsonException)
            {
                return [];
            }
        }

        /// <summary>Ghi cả file (có xuống dòng cho dễ đọc).</summary>
        private void Write()
        {
            var raw = Shops.OrderBy(p => p.Key).ToDictionary(p => p.Key.ToString(CultureInfo.InvariantCulture), p => p.Value);
            File.WriteAllText(_paths.EtsyShopsFile, JsonSerializer.Serialize(raw, JsonOptions));
        }
    }
}
