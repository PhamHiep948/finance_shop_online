// API /api/v1/attachments: tải về / xem và xóa chứng từ đính kèm.
using Asp.Versioning;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.Attachments.Commands;
using Fin.Service.Finance.UseCases.Attachments.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Tải về / xem và xóa chứng từ đính kèm.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/attachments")]
    public sealed class AttachmentsController : BaseApiController
    {
        /// <summary>
        /// GET /attachments/{id}: trả file chứng từ. Ảnh, PDF, file chữ mở thẳng trên trình duyệt; loại khác (hoặc có
        /// ?download=1) thì tải về với tên gốc. Không có file thì 404.
        /// </summary>
        [HttpGet("{id:long}")]
        public async Task<IActionResult> DownloadAsync(long id, [FromQuery] string? download)
        {
            var result = await Mediator.Send(new GetAttachmentFileQuery { Id = id });
            if (!result.Succeeded || result.Data is null)
            {
                return NotFound();
            }

            var file = result.Data;
            Response.Headers.XContentTypeOptions = "nosniff";
            return download != "1" && file.CanPreview
                ? PhysicalFile(file.Path, file.ContentType)
                : PhysicalFile(file.Path, file.ContentType, file.OriginalName);
        }

        /// <summary>DELETE /attachments/{id}: xóa chứng từ.</summary>
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteAsync(long id) => Ok(await Mediator.Send(new DeleteAttachmentCommand { Id = id }));
    }
}
