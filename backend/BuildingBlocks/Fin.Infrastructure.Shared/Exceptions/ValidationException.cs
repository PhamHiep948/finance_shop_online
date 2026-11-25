// Lỗi dữ liệu gửi lên không hợp lệ (do validator phát hiện), mang theo danh sách lỗi.
using FluentValidation.Results;

namespace Fin.Infrastructure.Shared.Exceptions
{
    /// <summary>Lỗi kiểm tra dữ liệu: middleware trả 400 kèm danh sách lỗi Errors.</summary>
    public class ValidationException : Exception
    {
        /// <summary>Tạo lỗi với câu báo mặc định "Dữ liệu gửi lên không hợp lệ."</summary>
        public ValidationException() : base("Dữ liệu gửi lên không hợp lệ.")
        {
        }

        /// <summary>Tạo lỗi với câu báo riêng.</summary>
        public ValidationException(string message) : base(message)
        {
        }

        /// <summary>Tạo lỗi với câu báo và lỗi gốc bên trong.</summary>
        public ValidationException(string message, Exception innerException) : base(message, innerException)
        {
        }

        /// <summary>Tạo lỗi từ kết quả FluentValidation: lấy các câu báo lỗi, bỏ câu trùng.</summary>
        public ValidationException(IEnumerable<ValidationFailure> failures) : this()
        {
            Errors = failures.Select(f => f.ErrorMessage).Distinct().ToList();
        }

        /// <summary>Các câu báo lỗi của từng trường.</summary>
        public List<string> Errors { get; } = [];
    }
}
