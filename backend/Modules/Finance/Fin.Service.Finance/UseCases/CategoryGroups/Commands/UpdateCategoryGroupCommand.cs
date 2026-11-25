// Yêu cầu sửa nhóm báo cáo; Name / CategoryIds để trống thì giữ nguyên.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.CategoryGroups.Commands
{
    /// <summary>Yêu cầu sửa nhóm báo cáo; Name / CategoryIds để trống thì giữ nguyên.</summary>
    public sealed class UpdateCategoryGroupCommand : IRequest<Response<bool>>
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public List<long>? CategoryIds { get; set; }
    }
}
