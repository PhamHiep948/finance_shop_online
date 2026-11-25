// Tạo DbContext lúc chạy lệnh dotnet ef (tạo migration), không dùng khi chạy app.
using Fin.Infrastructure.Finance.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Fin.Infrastructure.Finance.Contexts
{
    /// <summary>Factory cho công cụ dotnet ef.</summary>
    public sealed class FinanceContextFactory : IDesignTimeDbContextFactory<FinanceContext>
    {
        /// <summary>
        /// Chỉ dùng lúc tạo migration (dotnet ef migrations add): lấy chuỗi kết nối từ biến môi trường hoặc mặc định,
        /// cố định phiên bản MariaDB nên không cần database đang chạy.
        /// </summary>
        public FinanceContext CreateDbContext(string[] args)
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Finance")
                ?? "Server=127.0.0.1;Port=3307;Database=finance;User ID=root;Password=";
            var options = new DbContextOptionsBuilder<FinanceContext>()
                .UseMySql(connectionString, ServerVersion.Parse(FinanceDatabaseOptions.DefaultServerVersion))
                .Options;
            return new FinanceContext(options);
        }
    }
}
