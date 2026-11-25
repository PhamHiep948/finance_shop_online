// Khuôn trả về chung của mọi API: thành công hay không, câu báo, mã lỗi, dữ liệu.
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Extensions;

namespace Fin.Infrastructure.Shared.Wrappers
{
    /// <summary>Kết quả của một thao tác: Succeeded, Message, ErrorCode (khi lỗi), Errors (lỗi từng trường), Data.</summary>
    public class Response<T>
    {
        public bool Succeeded { get; set; }
        public string? Message { get; set; }
        public string? ErrorCode { get; set; }
        public List<string>? Errors { get; set; }
        public T? Data { get; set; }

        /// <summary>Tạo kết quả thành công kèm dữ liệu.</summary>
        public static Response<T> Ok(T data, string? message = null) => new() { Succeeded = true, Data = data, Message = message };

        /// <summary>Tạo kết quả lỗi với câu báo mặc định của mã lỗi.</summary>
        public static Response<T> Fail(ErrorCodeEnum errorCode) => Fail(errorCode, errorCode.GetDescription());

        /// <summary>Tạo kết quả lỗi với mã lỗi và câu báo riêng.</summary>
        public static Response<T> Fail(ErrorCodeEnum errorCode, string message) =>
            new() { Succeeded = false, Message = message, ErrorCode = errorCode.ToString() };
    }
}
