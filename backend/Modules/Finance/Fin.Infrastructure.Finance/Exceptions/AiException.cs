// Lỗi khi gọi AI cho trợ lý hỏi đáp (chưa có key, key sai, hết credit, quá tải, mất mạng…).
using Fin.Infrastructure.Shared.Exceptions;

namespace Fin.Infrastructure.Finance.Exceptions
{
    /// <summary>Lỗi AI: là lỗi nghiệp vụ nên trả 400 kèm câu báo cho người dùng.</summary>
    public sealed class AiException : ApiException
    {
        /// <summary>Tạo lỗi không kèm câu báo.</summary>
        public AiException()
        {
        }

        /// <summary>Tạo lỗi với câu báo cho người dùng.</summary>
        public AiException(string message) : base(message)
        {
        }

        /// <summary>Tạo lỗi với câu báo và lỗi gốc bên trong.</summary>
        public AiException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
