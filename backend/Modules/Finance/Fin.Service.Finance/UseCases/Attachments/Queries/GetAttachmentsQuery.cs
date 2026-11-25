// Yêu cầu lấy danh sách chứng từ của một khoản.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Attachments.Queries
{
    /// <summary>Yêu cầu lấy danh sách chứng từ của một khoản.</summary>
    public sealed class GetAttachmentsQuery : IRequest<Response<List<AttachmentResponse>>>
    {
        public string Kind { get; set; } = string.Empty;
        public long EntryId { get; set; }
    }
}
