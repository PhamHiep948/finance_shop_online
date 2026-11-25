// Truy vấn bảng chứng từ đính kèm bằng EF Core.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Contexts;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Model.Dto.Finance.Responses;
using Microsoft.EntityFrameworkCore;

namespace Fin.Infrastructure.Finance.Repositories
{
    /// <summary>Cài đặt IAttachmentRepository trên bảng attachments.</summary>
    public sealed class AttachmentRepository : IAttachmentRepository
    {
        private readonly FinanceContext _dbContext;

        /// <summary>Nhận DbContext dùng chung của request.</summary>
        public AttachmentRepository(FinanceContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>Các chứng từ của một khoản, theo thứ tự tải lên, dạng trả về cho frontend.</summary>
        public async Task<List<AttachmentResponse>> GetByEntryAsync(long entryId, CancellationToken cancellationToken)
        {
            return await _dbContext.Attachments.AsNoTracking()
                .Where(x => x.EntryId == entryId)
                .OrderBy(x => x.Id)
                .Select(x => new AttachmentResponse
                {
                    Id = x.Id,
                    EntryId = x.EntryId,
                    OriginalName = x.OriginalName,
                    ContentType = x.ContentType,
                    Size = x.SizeBytes,
                    CreatedAt = x.CreatedAt,
                })
                .ToListAsync(cancellationToken);
        }

        /// <summary>Một chứng từ theo id (được theo dõi để sửa / xóa); không có thì null.</summary>
        public async Task<Attachment?> GetByIdAsync(long id, CancellationToken cancellationToken)
        {
            return await _dbContext.Attachments.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        }

        /// <summary>Tên file đã lưu của mọi chứng từ thuộc các khoản này; danh sách rỗng thì không truy vấn.</summary>
        public async Task<List<string>> GetStoredNamesAsync(IReadOnlyCollection<long> entryIds, CancellationToken cancellationToken)
        {
            if (entryIds.Count == 0)
            {
                return [];
            }

            return await _dbContext.Attachments.AsNoTracking()
                .Where(x => entryIds.Contains(x.EntryId))
                .Select(x => x.StoredName)
                .ToListAsync(cancellationToken);
        }

        /// <summary>Đánh dấu thêm mới (lưu khi commit).</summary>
        public void Add(Attachment attachment) => _dbContext.Attachments.Add(attachment);

        /// <summary>Đánh dấu xóa (lưu khi commit).</summary>
        public void Remove(Attachment attachment) => _dbContext.Attachments.Remove(attachment);
    }
}
