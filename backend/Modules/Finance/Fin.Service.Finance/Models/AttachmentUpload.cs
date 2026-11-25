// Một file người dùng tải lên làm chứng từ.
namespace Fin.Service.Finance.Models
{
    /// <summary>File tải lên: tên file, dung lượng, và hàm mở luồng đọc nội dung.</summary>
    public sealed record AttachmentUpload(string FileName, long Length, Func<Stream> OpenReadStream);
}
