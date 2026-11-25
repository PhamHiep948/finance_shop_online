// Yêu cầu thêm danh mục: Type là loại trên địa chỉ API ("income", "expense", "scope"), Name là tên.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Categories.Commands
{
    /// <summary>Yêu cầu thêm danh mục: Type là loại trên địa chỉ API ("income", "expense", "scope"), Name là tên.</summary>
    public sealed class CreateCategoryCommand : IRequest<Response<CategoryResponse>>
    {
        public string Type { get; set; } = string.Empty;
        public string? Name { get; set; }
    }
}
