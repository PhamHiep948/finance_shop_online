// API /api/v1/category-groups: quản lý nhóm báo cáo.
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.CategoryGroups.Commands;
using Fin.Service.Finance.UseCases.CategoryGroups.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Quản lý nhóm báo cáo.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/category-groups")]
    public sealed class CategoryGroupsController : BaseApiController
    {
        /// <summary>GET: mọi nhóm báo cáo.</summary>
        [HttpGet]
        public async Task<IActionResult> GetAsync() => Ok(await Mediator.Send(new GetCategoryGroupsQuery()));

        /// <summary>POST: thêm nhóm.</summary>
        [HttpPost]
        public async Task<IActionResult> CreateAsync(CategoryGroupRequest request) =>
            Ok(await Mediator.Send(new CreateCategoryGroupCommand { Name = request.Name, CategoryIds = request.CategoryIds }));

        /// <summary>PUT /{id}: sửa tên / danh sách loại của nhóm.</summary>
        [HttpPut("{id:long}")]
        public async Task<IActionResult> UpdateAsync(long id, CategoryGroupRequest request) =>
            Ok(await Mediator.Send(new UpdateCategoryGroupCommand { Id = id, Name = request.Name, CategoryIds = request.CategoryIds }));

        /// <summary>DELETE /{id}: xóa nhóm.</summary>
        [HttpDelete("{id:long}")]
        public async Task<IActionResult> DeleteAsync(long id) => Ok(await Mediator.Send(new DeleteCategoryGroupCommand { Id = id }));
    }
}
