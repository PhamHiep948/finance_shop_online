// Chuyển key và token Etsy kiểu cũ (một shop, trong etsy.settings.json / etsy.tokens.json) sang shop đầu tiên.
using System.Text.Json;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Models;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Finance.Storage;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fin.Service.Finance.Services
{
    /// <summary>
    /// Trước khi có nhiều shop, app chỉ có một bộ key (mục "Etsy" trong etsy.settings.json) và một file token. Chạy một lần
    /// lúc API khởi động: khi chưa có file etsy.shops.json mà còn key / token kiểu cũ thì chép sang shop đầu tiên (chưa có
    /// shop nào thì tạo shop "Shop Etsy"), để người dùng không phải nhập lại key hay kết nối lại.
    /// </summary>
    public sealed class EtsyLegacyShopMigrator
    {
        /// <summary>Tên shop tạo ra khi chưa có shop nào.</summary>
        public const string DefaultShopName = "Shop Etsy";

        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IEtsyShopSecretStore _secrets;
        private readonly IOptionsMonitor<EtsyOptions> _options;
        private readonly FinanceStoragePaths _paths;
        private readonly ILogger<EtsyLegacyShopMigrator> _logger;

        /// <summary>Nhận unit of work, nơi lưu key, cấu hình Etsy kiểu cũ, đường dẫn file token cũ và logger.</summary>
        public EtsyLegacyShopMigrator(IFinanceUnitOfWork unitOfWork, IEtsyShopSecretStore secrets, IOptionsMonitor<EtsyOptions> options,
            FinanceStoragePaths paths, ILogger<EtsyLegacyShopMigrator> logger)
        {
            _unitOfWork = unitOfWork;
            _secrets = secrets;
            _options = options;
            _paths = paths;
            _logger = logger;
        }

        /// <summary>
        /// Luồng: đã có file etsy.shops.json thì thôi → đọc key cũ và token cũ, không có gì thì thôi → lấy shop đầu tiên
        /// (chưa có thì tạo) → ghi key, mã shop Etsy và token vào file mới. File cũ giữ nguyên (không còn được đọc). Lỗi
        /// (ví dụ database chưa chạy migration) chỉ ghi log, không chặn API khởi động.
        /// </summary>
        public async Task RunAsync(CancellationToken cancellationToken)
        {
            try
            {
                if (_secrets.FileExists)
                {
                    return;
                }
                var legacy = _options.CurrentValue;
                var token = ReadLegacyToken();
                var hasKeys = !string.IsNullOrWhiteSpace(legacy.ApiKey) && !string.IsNullOrWhiteSpace(legacy.SharedSecret);
                if (!hasKeys && token is null)
                {
                    return;
                }

                var shop = (await _unitOfWork.ShopRepository.GetAllAsync(cancellationToken)).FirstOrDefault();
                if (shop is null)
                {
                    shop = new Shop { Name = DefaultShopName };
                    _unitOfWork.ShopRepository.Add(shop);
                    await _unitOfWork.CommitAsync(cancellationToken);
                }
                _secrets.Update(shop.Id, s =>
                {
                    s.ApiKey = legacy.ApiKey.Trim();
                    s.SharedSecret = legacy.SharedSecret.Trim();
                    s.EtsyShopId = legacy.ShopId.Trim();
                    s.Token = token;
                });
                _logger.LogInformation("Moved the single-shop Etsy keys and token to shop {ShopId}", shop.Id);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogWarning(e, "Could not move the single-shop Etsy keys to the shop list");
            }
        }

        /// <summary>Đọc file token kiểu cũ (cùng dạng với EtsyToken); không có hoặc hỏng thì null.</summary>
        private EtsyToken? ReadLegacyToken()
        {
            try
            {
                return File.Exists(_paths.EtsyTokenFile) ? JsonSerializer.Deserialize<EtsyToken>(File.ReadAllText(_paths.EtsyTokenFile)) : null;
            }
            catch (Exception e) when (e is IOException or JsonException)
            {
                return null;
            }
        }
    }
}
