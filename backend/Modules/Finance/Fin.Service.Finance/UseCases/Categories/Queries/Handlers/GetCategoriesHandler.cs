// Handler xử lý: lấy danh mục của một loại kèm số khoản đang dùng; loại sai thì báo không tìm thấy.
using Fin.Domain.Finance.Constants;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Categories.Queries.Handlers
{
    /// <summary>Handler MediatR: lấy danh mục của một loại kèm số khoản đang dùng; loại sai thì báo không tìm thấy.</summary>
    public sealed class GetCategoriesHandler : IRequestHandler<GetCategoriesQuery, Response<List<CategoryResponse>>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetCategoriesHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Lấy danh mục của một loại kèm số khoản đang dùng; loại sai thì báo không tìm thấy.</summary>
        public async Task<Response<List<CategoryResponse>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
        {
            var kind = CategoryKinds.FromRoute(request.Type);
            if (kind is null)
            {
                return Response<List<CategoryResponse>>.Fail(ErrorCodeEnum.CAT_ERR_001);
            }
            return Response<List<CategoryResponse>>.Ok(await _unitOfWork.CategoryRepository.GetListAsync(kind, cancellationToken));
        }
    }
}
