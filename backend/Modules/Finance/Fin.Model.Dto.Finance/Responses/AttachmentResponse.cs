// Thông tin một chứng từ đính kèm trả về cho frontend.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>Chứng từ: id, khoản chứa nó, tên gốc, loại file, dung lượng (byte), thời điểm tải lên.</summary>
    public sealed class AttachmentResponse
    {
        public long Id { get; set; }
        public long EntryId { get; set; }
        public string OriginalName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
