// Giao diện truy cập bảng chứng từ đính kèm.
using Fin.Domain.Finance.Entities;
using Fin.Model.Dto.Finance.Responses;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi bảng chứng từ.</summary>
    public interface IAttachmentRepository
    {
        /// <summary>Các chứng từ của một khoản.</summary>
        Task<List<AttachmentResponse>> GetByEntryAsync(long entryId, CancellationToken cancellationToken);

        /// <summary>Một chứng từ theo id; không có thì null.</summary>
        Task<Attachment?> GetByIdAsync(long id, CancellationToken cancellationToken);

        /// <summary>Tên file đã lưu của mọi chứng từ thuộc các khoản này (để xóa file khi xóa hẳn khoản).</summary>
        Task<List<string>> GetStoredNamesAsync(IReadOnlyCollection<long> entryIds, CancellationToken cancellationToken);

        /// <summary>Thêm chứng từ (lưu khi commit).</summary>
        void Add(Attachment attachment);

        /// <summary>Xóa chứng từ (lưu khi commit).</summary>
        void Remove(Attachment attachment);
    }
}
