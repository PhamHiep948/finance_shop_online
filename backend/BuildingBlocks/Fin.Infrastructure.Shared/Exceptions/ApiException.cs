// Lỗi nghiệp vụ chủ động ném ra; middleware trả về 400 kèm câu báo lỗi.
namespace Fin.Infrastructure.Shared.Exceptions
{
    /// <summary>Lỗi nghiệp vụ (dữ liệu không hợp lệ theo quy tắc): middleware trả 400 với đúng câu báo lỗi.</summary>
    public class ApiException : Exception
    {
        /// <summary>Tạo lỗi không kèm câu báo.</summary>
        public ApiException()
        {
        }

        /// <summary>Tạo lỗi với câu báo cho người dùng.</summary>
        public ApiException(string message) : base(message)
        {
        }

        /// <summary>Tạo lỗi với câu báo và lỗi gốc bên trong.</summary>
        public ApiException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
