// Yêu cầu xóa một chứng từ theo id.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Attachments.Commands
{
    /// <summary>Yêu cầu xóa một chứng từ theo id.</summary>
    public sealed class DeleteAttachmentCommand : IRequest<Response<bool>>
    {
        public long Id { get; set; }
    }
}
