// Giao diện truy cập bảng từ điển dịch giao diện.
using Fin.Domain.Finance.Entities;

namespace Fin.Infrastructure.Finance.Interfaces
{
    /// <summary>Đọc / ghi bản dịch.</summary>
    public interface ITranslationRepository
    {
        /// <summary>Mọi dòng trong từ điển.</summary>
        Task<List<Translation>> GetAllAsync(CancellationToken cancellationToken);

        /// <summary>Các dòng có mã SHA-256 nằm trong danh sách.</summary>
        Task<List<Translation>> GetByHashesAsync(IReadOnlyCollection<string> hashes, CancellationToken cancellationToken);

        /// <summary>Thêm dòng (lưu khi commit).</summary>
        void Add(Translation translation);

        /// <summary>Xóa dòng (lưu khi commit).</summary>
        void Remove(Translation translation);
    }
}
