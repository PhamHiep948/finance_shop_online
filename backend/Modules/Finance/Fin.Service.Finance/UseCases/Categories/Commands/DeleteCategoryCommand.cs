// Yêu cầu xóa danh mục theo loại và id.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Categories.Commands
{
    /// <summary>Yêu cầu xóa danh mục theo loại và id.</summary>
    public sealed class DeleteCategoryCommand : IRequest<Response<bool>>
    {
        public string Type { get; set; } = string.Empty;
        public long Id { get; set; }
    }
}
