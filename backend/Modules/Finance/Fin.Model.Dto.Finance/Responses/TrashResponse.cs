// Danh sách thùng rác.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Số ngày giữ trong thùng rác trước khi tự xóa hẳn, và các khoản đang ở thùng rác.</summary>
    public sealed class TrashResponse
    {
        public int RetentionDays { get; set; }
        public IReadOnlyList<LedgerEntryResponse> Items { get; set; } = [];
    }
}
