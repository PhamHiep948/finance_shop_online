// Thông tin file chứng từ để API trả file về trình duyệt.
namespace Fin.Model.Dto.Finance.Responses
{
    /// <summary>
    /// Đường dẫn file trên đĩa, loại file, tên gốc, và có xem trực tiếp trên trình duyệt được không (ảnh, PDF).
    /// </summary>
    public sealed class AttachmentFileResponse
    {
        public string Path { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public string OriginalName { get; set; } = string.Empty;
        public bool CanPreview { get; set; }
    }
}
