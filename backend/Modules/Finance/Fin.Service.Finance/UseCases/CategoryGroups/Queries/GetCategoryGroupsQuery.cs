// Yêu cầu lấy mọi nhóm báo cáo.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.CategoryGroups.Queries
{
    /// <summary>Yêu cầu lấy mọi nhóm báo cáo.</summary>
    public sealed class GetCategoryGroupsQuery : IRequest<Response<List<CategoryGroupResponse>>>
    {
    }
}
