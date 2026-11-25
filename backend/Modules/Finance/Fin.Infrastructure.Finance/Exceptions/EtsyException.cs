// Lỗi khi làm việc với Etsy (chưa kết nối, Etsy trả lỗi…).
using Fin.Infrastructure.Shared.Exceptions;

namespace Fin.Infrastructure.Finance.Exceptions
{
    /// <summary>Lỗi Etsy: là lỗi nghiệp vụ nên trả 400 kèm câu báo cho người dùng.</summary>
    public sealed class EtsyException : ApiException
    {
        /// <summary>Tạo lỗi không kèm câu báo.</summary>
        public EtsyException()
        {
        }

        /// <summary>Tạo lỗi với câu báo cho người dùng.</summary>
        public EtsyException(string message) : base(message)
        {
        }

        /// <summary>Tạo lỗi với câu báo và lỗi gốc bên trong.</summary>
        public EtsyException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
