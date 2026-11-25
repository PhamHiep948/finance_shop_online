// Giao diện unit of work: lưu thay đổi và chạy thao tác trong transaction.
namespace Fin.UnitOfWork
{
    /// <summary>Unit of work: lưu thay đổi và chạy thao tác trong transaction.</summary>
    public interface IUnitOfWork
    {
        /// <summary>Lưu mọi thay đổi đang chờ xuống database.</summary>
        Task CommitAsync(CancellationToken cancellationToken = default);

        /// <summary>Chạy `action` trong một transaction (lỗi thì rollback).</summary>
        Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default);
    }
}
