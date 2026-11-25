// Yêu cầu xóa nhóm báo cáo theo id.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.CategoryGroups.Commands
{
    /// <summary>Yêu cầu xóa nhóm báo cáo theo id.</summary>
    public sealed class DeleteCategoryGroupCommand : IRequest<Response<bool>>
    {
        public long Id { get; set; }
    }
}
