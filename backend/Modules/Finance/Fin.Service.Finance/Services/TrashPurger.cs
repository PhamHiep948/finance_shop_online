// Xóa hẳn khoản trong thùng rác (kèm file chứng từ).
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Service.Finance.Constants;

namespace Fin.Service.Finance.Services
{
    /// <summary>Xóa hẳn khoản: xóa dòng trong database, ghi lịch sử, rồi xóa file chứng từ trên đĩa.</summary>
    public sealed class TrashPurger
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IAttachmentFileStore _fileStore;
        private readonly AuditTrail _auditTrail;
        private readonly TimeProvider _timeProvider;

        /// <summary>Nhận unit of work, nơi lưu file, lịch sử và đồng hồ.</summary>
        public TrashPurger(IFinanceUnitOfWork unitOfWork, IAttachmentFileStore fileStore, AuditTrail auditTrail, TimeProvider timeProvider)
        {
            _unitOfWork = unitOfWork;
            _fileStore = fileStore;
            _auditTrail = auditTrail;
            _timeProvider = timeProvider;
        }

        /// <summary>Xóa hẳn các khoản đã nằm trong thùng rác quá số ngày quy định. Trả về số khoản đã xóa.</summary>
        public async Task<int> PurgeExpiredAsync(CancellationToken cancellationToken)
        {
            var cutoff = _timeProvider.GetLocalNow().DateTime.AddDays(-FinanceConstants.TrashRetentionDays);
            var expired = await _unitOfWork.LedgerEntryRepository.GetDeletedAsync(cutoff, cancellationToken);
            return await PurgeAsync(expired, $"Tự xóa sau {FinanceConstants.TrashRetentionDays} ngày trong thùng rác", cancellationToken);
        }

        /// <summary>
        /// Xóa hẳn các khoản đã cho. Luồng: lấy tên file chứng từ → xóa khoản và ghi lịch sử (dòng chứng từ trong
        /// database tự xóa theo nhờ cascade) → lưu → rồi mới xóa file trên đĩa, để lỡ lưu lỗi thì không có dòng nào mất
        /// file. Trả về số khoản đã xóa.
        /// </summary>
        public async Task<int> PurgeAsync(IReadOnlyList<LedgerEntry> entries, string reason, CancellationToken cancellationToken)
        {
            if (entries.Count == 0)
            {
                return 0;
            }

            var storedNames = await _unitOfWork.AttachmentRepository.GetStoredNamesAsync(entries.Select(e => e.Id).ToList(), cancellationToken);
            foreach (var entry in entries)
            {
                _unitOfWork.LedgerEntryRepository.Remove(entry);
                _auditTrail.Log(entry.Kind, entry.Id, AuditActions.Purge, entry.Description, reason);
            }
            await _unitOfWork.CommitAsync(cancellationToken);

            foreach (var storedName in storedNames)
            {
                _fileStore.Delete(storedName);
            }
            return entries.Count;
        }
    }
}
