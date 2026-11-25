// API chung cho khoản thu và khoản chi (lớp con chọn loại khoản).
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.Models;
using Fin.Service.Finance.UseCases.Attachments.Commands;
using Fin.Service.Finance.UseCases.Attachments.Queries;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;
using Fin.Service.Finance.UseCases.LedgerEntries.Queries;
using Fin.Infrastructure.Shared.ErrorCodes;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Các API thêm / sửa / xóa / xem khoản và chứng từ, dùng chung cho /incomes và /expenses.</summary>
    public abstract class LedgerEntriesControllerBase : BaseApiController
    {
        /// <summary>Loại khoản do lớp con quy định (INCOME / EXPENSE).</summary>
        protected abstract string Kind { get; }

        /// <summary>GET: danh sách khoản theo trang và bộ lọc.</summary>
        [HttpGet]
        public async Task<IActionResult> SearchAsync([FromQuery] LedgerSearchRequest request) =>
            Ok(await Mediator.Send(new GetLedgerEntriesQuery { Kind = Kind, Search = request }));

        /// <summary>GET /{id}: một khoản.</summary>
        [HttpGet("{id:long}")]
        public async Task<IActionResult> GetAsync(long id) =>
            Ok(await Mediator.Send(new GetLedgerEntryByIdQuery { Kind = Kind, Id = id }));

        /// <summary>POST: thêm khoản.</summary>
        [HttpPost]
        public async Task<IActionResult> CreateAsync(LedgerEntryRequest request) =>
            Ok(await Mediator.Send(new CreateLedgerEntryCommand { Kind = Kind, Payload = request }));

        /// <summary>PUT /{id}: sửa khoản.</summary>
        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateAsync(long id, LedgerEntryRequest request) =>
            Ok(await Mediator.Send(new UpdateLedgerEntryCommand { Kind = Kind, Id = id, Payload = request }));

        /// <summary>DELETE /{id}: chuyển khoản vào thùng rác.</summary>
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteAsync(long id) =>
            Ok(await Mediator.Send(new DeleteLedgerEntryCommand { Kind = Kind, Id = id }));

        /// <summary>GET /{id}/attachments: chứng từ của khoản.</summary>
        [HttpGet("{id:long}/attachments")]
        public async Task<IActionResult> GetAttachmentsAsync(long id) =>
            Ok(await Mediator.Send(new GetAttachmentsQuery { Kind = Kind, EntryId = id }));

        /// <summary>
        /// POST /{id}/attachments: tải file lên làm chứng từ. Phải gửi dạng multipart/form-data; đọc các file trong form rồi
        /// chuyển cho handler kiểm tra và lưu.
        /// </summary>
        [HttpPost("{id:long}/attachments")]
        public async Task<IActionResult> UploadAttachmentsAsync(long id)
        {
            if (!Request.HasFormContentType)
            {
                return Ok(Fin.Infrastructure.Shared.Wrappers.Response<bool>.Fail(ErrorCodeEnum.ATT_ERR_003));
            }

            var form = await Request.ReadFormAsync(HttpContext.RequestAborted);
            var files = form.Files
                .Select(f => new AttachmentUpload(f.FileName, f.Length, f.OpenReadStream))
                .ToList();
            return Ok(await Mediator.Send(new UploadAttachmentsCommand { Kind = Kind, EntryId = id, Files = files }));
        }
    }
}
