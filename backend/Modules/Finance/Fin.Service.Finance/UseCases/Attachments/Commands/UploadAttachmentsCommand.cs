// Yêu cầu tải các file lên làm chứng từ của một khoản (loại khoản, id khoản, danh sách file).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Models;
using MediatR;

namespace Fin.Service.Finance.UseCases.Attachments.Commands
{
    /// <summary>Yêu cầu tải các file lên làm chứng từ của một khoản (loại khoản, id khoản, danh sách file).</summary>
    public sealed class UploadAttachmentsCommand : IRequest<Response<List<AttachmentResponse>>>
    {
        public string Kind { get; set; } = string.Empty;
        public long EntryId { get; set; }
        public IReadOnlyList<AttachmentUpload> Files { get; set; } = [];
    }
}
