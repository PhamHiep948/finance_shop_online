// Middleware bắt mọi lỗi chưa xử lý và trả về JSON dạng Response với mã HTTP phù hợp.
using System.Data.Common;
using System.Net;
using System.Text.Json;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Exceptions;
using Fin.Infrastructure.Shared.Extensions;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Presentation.Shared.Options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Fin.Presentation.Shared.Middlewares
{
    /// <summary>
    /// Bắt lỗi của mọi request và đổi thành JSON Response (câu báo tiếng Việt giữ nguyên dấu, không bị mã hóa \u).
    /// </summary>
    public sealed class ErrorHandlerMiddleware
    {
        private const string DatabaseErrorMessage = "Không kết nối được MySQL. Kiểm tra XAMPP, chuỗi kết nối và đã chạy Fin.Migration chưa.";
        private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlerMiddleware> _logger;
        private readonly AppSettingOption _appSettings;

        /// <summary>Nhận middleware tiếp theo, logger và cấu hình (có hiện chi tiết lỗi hay không).</summary>
        public ErrorHandlerMiddleware(RequestDelegate next, ILogger<ErrorHandlerMiddleware> logger, IOptions<AppSettingOption> appSettings)
        {
            _next = next;
            _logger = logger;
            _appSettings = appSettings.Value;
        }

        /// <summary>
        /// Chạy request; có lỗi thì trả JSON lỗi. Nếu đã bắt đầu gửi phản hồi (header đã đi) thì không viết được JSON
        /// nữa: chỉ ghi log rồi ném lỗi tiếp.
        /// </summary>
        public async Task Invoke(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception error)
            {
                if (context.Response.HasStarted)
                {
                    _logger.LogError(error, "Unhandled exception after the response started for {Method} {Path}", context.Request.Method, context.Request.Path);
                    throw;
                }

                await WriteJsonAsync(context, error);
            }
        }

        /// <summary>
        /// Chọn mã HTTP theo loại lỗi: lỗi dữ liệu / nghiệp vụ → 400, không tìm thấy → 404, lỗi database → 500 với câu
        /// hướng dẫn kiểm tra MySQL, lỗi khác → 500. Lỗi khác chỉ hiện chi tiết khi bật EnableErrorDetail; bình thường
        /// chỉ trả câu chung vì chi tiết có thể lộ chuỗi kết nối hay tên bảng.
        /// </summary>
        private async Task WriteJsonAsync(HttpContext context, Exception error)
        {
            var response = context.Response;
            response.ContentType = "application/json";
            var body = new Response<string> { Succeeded = false, Message = error.Message, ErrorCode = ErrorCodeEnum.COM_ERR_000.ToString() };

            switch (error)
            {
                case ValidationException e:
                    response.StatusCode = (int)HttpStatusCode.BadRequest;
                    body.Errors = e.Errors;
                    body.Message = e.Errors.Count > 0 ? string.Join(" ", e.Errors) : e.Message;
                    break;
                case ApiException:
                    response.StatusCode = (int)HttpStatusCode.BadRequest;
                    break;
                case KeyNotFoundException:
                    response.StatusCode = (int)HttpStatusCode.NotFound;
                    break;
                case DbException:
                    response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    _logger.LogError(error, "Database failure for {Method} {Path}", context.Request.Method, context.Request.Path);
                    body.Message = DatabaseErrorMessage;
                    break;
                default:
                    response.StatusCode = (int)HttpStatusCode.InternalServerError;
                    _logger.LogError(error, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
                    if (_appSettings.EnableErrorDetail)
                    {
                        body.Data = error.ToString();
                    }
                    else
                    {
                        body.Message = ErrorCodeEnum.COM_ERR_000.GetDescription();
                    }
                    break;
            }

            await response.WriteAsync(JsonSerializer.Serialize(body, SerializerOptions));
        }
    }
}
