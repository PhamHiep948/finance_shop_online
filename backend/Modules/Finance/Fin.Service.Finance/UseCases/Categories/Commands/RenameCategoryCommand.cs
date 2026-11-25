// Yêu cầu đổi tên danh mục theo loại và id.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Categories.Commands
{
    /// <summary>Yêu cầu đổi tên danh mục theo loại và id.</summary>
    public sealed class RenameCategoryCommand : IRequest<Response<CategoryResponse>>
    {
        public string Type { get; set; } = string.Empty;
        public long Id { get; set; }
        public string? Name { get; set; }
    }
}
