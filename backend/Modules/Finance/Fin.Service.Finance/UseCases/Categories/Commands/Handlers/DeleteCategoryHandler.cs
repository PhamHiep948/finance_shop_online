// Handler xử lý: xóa danh mục.
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Categories.Commands.Handlers
{
    /// <summary>Handler MediatR: xóa danh mục.</summary>
    public sealed class DeleteCategoryHandler : IRequestHandler<DeleteCategoryCommand, Response<bool>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly AuditTrail _auditTrail;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public DeleteCategoryHandler(IFinanceUnitOfWork unitOfWork, AuditTrail auditTrail)
        {
            _unitOfWork = unitOfWork;
            _auditTrail = auditTrail;
        }

        /// <summary>
        /// Xóa danh mục.
        /// Phạm vi: xóa được ngay (xem DeleteScopeAsync), trừ khi còn khoản chi đã kiểm tra (đang khóa) dùng nó. Loại thu / chi: không xóa được khi còn khoản đang dùng hoặc còn khoản
        /// trong thùng rác thuộc loại đó; không còn thì xóa và ghi lịch sử.
        /// </summary>
        public async Task<Response<bool>> Handle(DeleteCategoryCommand request, CancellationToken cancellationToken)
        {
            var kind = CategoryKinds.FromRoute(request.Type);
            var category = kind is null ? null : await _unitOfWork.CategoryRepository.GetByIdAsync(request.Id, kind, cancellationToken);
            if (kind is null || category is null)
            {
                return Response<bool>.Fail(ErrorCodeEnum.CAT_ERR_001);
            }

            if (kind == CategoryKinds.Scope)
            {
                var locked = await _unitOfWork.CategoryRepository.CountCheckedScopeAsync(category.Id, cancellationToken);
                return locked > 0
                    ? Response<bool>.Fail(ErrorCodeEnum.CAT_ERR_003,
                        $"Phạm vi này đang dùng ở {locked} khoản chi đã kiểm tra (đang khóa). Bỏ kiểm tra các khoản đó hoặc đổi phạm vi của chúng trước khi xóa.")
                    : Response<bool>.Ok(await DeleteScopeAsync(category, cancellationToken));
            }

            var used = await _unitOfWork.CategoryRepository.CountEntriesAsync(category.Id, kind, false, cancellationToken);
            if (used > 0)
            {
                return Response<bool>.Fail(ErrorCodeEnum.CAT_ERR_003,
                    $"Loại này đang được dùng bởi {used} khoản. Hãy chuyển các khoản đó sang loại khác trước khi xóa.");
            }

            var inTrash = await _unitOfWork.CategoryRepository.CountEntriesAsync(category.Id, kind, true, cancellationToken);
            if (inTrash > 0)
            {
                return Response<bool>.Fail(ErrorCodeEnum.CAT_ERR_004,
                    $"Thùng rác còn {inTrash} khoản thuộc loại này. Hãy khôi phục hoặc xóa vĩnh viễn chúng trước.");
            }

            _unitOfWork.CategoryRepository.Remove(category);
            _auditTrail.Log(AuditActions.EntityCategory, category.Id, AuditActions.Delete, category.Name, CategoryKinds.Label(kind));
            await _unitOfWork.CommitAsync(cancellationToken);
            return Response<bool>.Ok(true);
        }

        /// <summary>
        /// Xóa phạm vi: các khoản đang dùng nó (kể cả trong thùng rác) chỉ bị để trống phạm vi; xóa và ghi lịch sử trong
        /// một transaction. Gọi sau khi đã chắc không có khoản chi đã kiểm tra nào dùng phạm vi này (khoản đó đang khóa).
        /// </summary>
        private async Task<bool> DeleteScopeAsync(Category scope, CancellationToken cancellationToken)
        {
            return await _unitOfWork.ExecuteInTransactionAsync(async () =>
            {
                var cleared = await _unitOfWork.CategoryRepository.ClearScopeAsync(scope.Id, cancellationToken);
                _unitOfWork.CategoryRepository.Remove(scope);
                var detail = CategoryKinds.Label(CategoryKinds.Scope);
                _auditTrail.Log(AuditActions.EntityCategory, scope.Id, AuditActions.Delete, scope.Name,
                    cleared > 0 ? $"{detail} · {cleared} khoản chuyển về để trống" : detail);
                return true;
            }, cancellationToken);
        }
    }
}
