// Tên cấu hình kết nối database.
namespace Fin.Infrastructure.Finance.Options
{
    /// <summary>Tên chuỗi kết nối, khóa cấu hình phiên bản MariaDB / MySQL và phiên bản mặc định.</summary>
    public static class FinanceDatabaseOptions
    {
        public const string ConnectionStringName = "Finance";
        public const string ServerVersionKey = "Database:ServerVersion";
        public const string DefaultServerVersion = "10.4.32-mariadb";
    }
}
