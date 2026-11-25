// Controller gốc cho mọi API: tắt cache trình duyệt và cho sẵn MediatR để gửi command / query.
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Fin.Presentation.Shared.Controllers
{
    /// <summary>Controller gốc: không cho trình duyệt cache kết quả API, có sẵn Mediator để gọi handler.</summary>
    [ApiController]
    [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
    public abstract class BaseApiController : ControllerBase
    {
        private IMediator? _mediator;

        /// <summary>MediatR lấy từ DI khi dùng lần đầu, dùng để gửi command / query tới handler.</summary>
        protected IMediator Mediator => _mediator ??= HttpContext.RequestServices.GetRequiredService<IMediator>();
    }
}
