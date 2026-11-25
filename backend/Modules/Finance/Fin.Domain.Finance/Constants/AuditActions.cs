// Tên các thao tác ghi vào lịch sử chỉnh sửa (audit log).
namespace Fin.Domain.Finance.Constants
{
    /// <summary>
    /// Loại thao tác trong lịch sử: thêm, sửa, xóa (vào thùng rác), khôi phục, xóa hẳn, thêm / xóa chứng từ.
    /// EntityCategory là loại đối tượng "danh mục" (khi lịch sử ghi về danh mục thay vì khoản thu / chi);
    /// EntityTranslation là loại đối tượng "bản dịch" (sửa bản dịch tiếng Đức / bỏ qua một chữ giao diện).
    /// </summary>
    public static class AuditActions
    {
        public const string Create = "CREATE";
        public const string Update = "UPDATE";
        public const string Delete = "DELETE";
        public const string Restore = "RESTORE";
        public const string Purge = "PURGE";
        public const string AttachAdd = "ATTACH_ADD";
        public const string AttachDelete = "ATTACH_DELETE";

        public const string EntityCategory = "CATEGORY";
        public const string EntityTranslation = "TRANSLATION";
    }
}
