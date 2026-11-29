// Đọc / ghi cài đặt AI (key, model, thứ tự thử) trong file ai.settings.json.
using Fin.Infrastructure.Finance.Options;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Nơi lưu cài đặt AI để sửa được ngay trên trang web (tách giao diện để test thay bản giả).</summary>
    public interface IAiSettingsStore
    {
        /// <summary>Đọc cài đặt AI hiện có; trả về bản sao riêng, sửa thoải mái không ảnh hưởng cấu hình đang dùng.</summary>
        AiOptions Read();

        /// <summary>Ghi thứ tự thử và key / model / địa chỉ API của từng nhà cung cấp; app dùng cài đặt mới ngay, không cần khởi động lại.</summary>
        void Save(AiOptions settings);
    }
}
