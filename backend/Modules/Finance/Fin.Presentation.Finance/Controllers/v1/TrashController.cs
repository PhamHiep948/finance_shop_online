// API /api/v1/trash: thùng rác: xem, khôi phục, xóa hẳn, làm trống.
using Asp.Versioning;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.Trash.Commands;
using Fin.Service.Finance.UseCases.Trash.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Thùng rác: xem, khôi phục, xóa hẳn, làm trống.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/trash")]
    public sealed class TrashController : BaseApiController
    {
        /// <summary>GET /trash: các khoản trong thùng rác (khoản quá hạn bị xóa hẳn trước).</summary>
        [HttpGet]
        public async Task<IActionResult> GetAsync() => Ok(await Mediator.Send(new GetTrashQuery()));

        /// <summary>POST /trash/{id}/restore: khôi phục khoản.</summary>
        [HttpPost("{id:long}/restore")]
        public async Task<IActionResult> RestoreAsync(long id) => Ok(await Mediator.Send(new RestoreEntryCommand { Id = id }));

        /// <summary>DELETE /trash/{id}: xóa hẳn một khoản.</summary>
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> PurgeAsync(long id) => Ok(await Mediator.Send(new PurgeEntryCommand { Id = id }));

        /// <summary>DELETE /trash: làm trống thùng rác.</summary>
        [HttpDelete]
        public async Task<IActionResult> EmptyAsync() => Ok(await Mediator.Send(new EmptyTrashCommand()));
    }
}
