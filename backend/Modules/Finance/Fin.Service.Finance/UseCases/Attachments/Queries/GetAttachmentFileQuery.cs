// Yêu cầu lấy file của một chứng từ để tải về / xem.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Attachments.Queries
{
    /// <summary>Yêu cầu lấy file của một chứng từ để tải về / xem.</summary>
    public sealed class GetAttachmentFileQuery : IRequest<Response<AttachmentFileResponse>>
    {
        public long Id { get; set; }
    }
}
