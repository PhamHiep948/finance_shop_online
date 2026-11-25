// Unit of work gốc dùng EF Core: lưu thay đổi và chạy nhiều thao tác trong một transaction.
using Microsoft.EntityFrameworkCore;

namespace Fin.UnitOfWork
{
    /// <summary>Unit of work gốc: bọc DbContext để lưu thay đổi và chạy transaction.</summary>
    public class BaseUnitOfWork : IUnitOfWork
    {
        /// <summary>Nhận DbContext dùng chung cho cả request.</summary>
        public BaseUnitOfWork(DbContext context) => Context = context;

        protected DbContext Context { get; }

        /// <summary>Lưu mọi thay đổi đang chờ xuống database.</summary>
        public virtual async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            await Context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// Chạy `action` trong một transaction: thành công thì lưu và commit, lỗi thì rollback rồi ném lỗi tiếp.
        /// Đang ở trong transaction khác thì chạy luôn trong transaction đó. Dùng execution strategy của EF để tự thử lại
        /// khi kết nối database chập chờn.
        /// </summary>
        public virtual async Task<T> ExecuteInTransactionAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default)
        {
            if (Context.Database.CurrentTransaction is not null)
            {
                var nested = await action();
                await Context.SaveChangesAsync(cancellationToken);
                return nested;
            }

            var strategy = Context.Database.CreateExecutionStrategy();
            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await Context.Database.BeginTransactionAsync(cancellationToken);
                try
                {
                    var result = await action();
                    await Context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                    return result;
                }
                catch
                {
                    await transaction.RollbackAsync(cancellationToken);
                    throw;
                }
            });
        }
    }
}
