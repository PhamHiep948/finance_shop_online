// API /api/v1/ai-settings: xem (key đã che) và lưu cài đặt AI của trợ lý hỏi đáp ngay trên trang web.
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.AiSettings.Commands;
using Fin.Service.Finance.UseCases.AiSettings.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Cài đặt AI của trợ lý hỏi đáp: key, model, thứ tự thử các nhà cung cấp.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/ai-settings")]
    public sealed class AiSettingsController : BaseApiController
    {
        /// <summary>GET: cài đặt AI hiện có; key chỉ hiện 4 ký tự cuối.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAsync() => Ok(await Mediator.Send(new GetAiSettingsQuery()));

        /// <summary>PUT: lưu cài đặt AI (ô key bỏ trống = giữ key cũ); trả cài đặt mới với key đã che.</summary>
        [HttpPut]
        public async Task<IActionResult> UpdateAsync(AiSettingsRequest request) =>
            Ok(await Mediator.Send(new UpdateAiSettingsCommand { Order = request.Order, Providers = request.Providers }));
    }
}
