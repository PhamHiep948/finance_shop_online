// Giao diện lưu file chứng từ trên đĩa.
namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Nơi lưu file chứng từ (thư mục uploads).</summary>
    public interface IAttachmentFileStore
    {
        /// <summary>Lưu nội dung file với đuôi `extension`; trả về tên file đã lưu (tên ngẫu nhiên).</summary>
        Task<string> SaveAsync(Stream content, string extension, CancellationToken cancellationToken);

        /// <summary>Đường dẫn đầy đủ trên đĩa của file đã lưu.</summary>
        string GetPath(string storedName);

        /// <summary>Xóa file đã lưu (không có thì bỏ qua).</summary>
        void Delete(string storedName);
    }
}
