// API /api/v1/translations: từ điển dịch giao diện (tiếng Việt → tiếng Đức).
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.Translations.Commands;
using Fin.Service.Finance.UseCases.Translations.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Từ điển dịch giao diện (tiếng Việt → tiếng Đức).</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/translations")]
    public sealed class TranslationsController : BaseApiController
    {
        /// <summary>GET: toàn bộ từ điển.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAsync() => Ok(await Mediator.Send(new GetTranslationsQuery()));

        /// <summary>PUT: lưu bản dịch của các chữ gửi lên.</summary>
        [HttpPut]
        public async Task<IActionResult> SaveAsync(List<TranslationRequest> items) =>
            Ok(await Mediator.Send(new SaveTranslationsCommand { Items = items }));

        /// <summary>POST /discover: thêm các chữ mới web gom được trên màn hình và ghi nhận trang đang hiện chúng.</summary>
        [HttpPost("discover")]
        public async Task<IActionResult> DiscoverAsync(TranslationDiscoverRequest request) =>
            Ok(await Mediator.Send(new DiscoverTranslationsCommand { Sources = request.Sources, Page = request.Page }));

        /// <summary>POST /delete: xóa các chữ gửi lên khỏi từ điển.</summary>
        [HttpPost("delete")]
        public async Task<IActionResult> DeleteAsync(TranslationDiscoverRequest request) =>
            Ok(await Mediator.Send(new DeleteTranslationsCommand { Sources = request.Sources }));
    }
}
