// Entity chứng từ đính kèm (ảnh, PDF…) của một khoản thu / chi.
using Fin.Domain.Shared.Common;

namespace Fin.Domain.Finance.Entities
{
    /// <summary>
    /// Chứng từ đính kèm: tên file gốc người dùng tải lên, tên file lưu trên đĩa, loại file, dung lượng, thời điểm tải.
    /// </summary>
    public sealed class Attachment : BaseEntity
    {
        public long EntryId { get; set; }
        public string OriginalName { get; set; } = string.Empty;
        public string StoredName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime CreatedAt { get; set; }

        public LedgerEntry? Entry { get; set; }
    }
}
