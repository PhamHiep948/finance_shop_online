// Handler xử lý: xóa hẳn mọi khoản trong thùng rác (kèm file chứng từ); trả về số khoản đã xóa.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Trash.Commands.Handlers
{
    /// <summary>Handler MediatR: xóa hẳn mọi khoản trong thùng rác (kèm file chứng từ); trả về số khoản đã xóa.</summary>
    public sealed class EmptyTrashHandler : IRequestHandler<EmptyTrashCommand, Response<PurgeResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly TrashPurger _purger;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public EmptyTrashHandler(IFinanceUnitOfWork unitOfWork, TrashPurger purger)
        {
            _unitOfWork = unitOfWork;
            _purger = purger;
        }

        /// <summary>Xóa hẳn mọi khoản trong thùng rác (kèm file chứng từ); trả về số khoản đã xóa.</summary>
        public async Task<Response<PurgeResponse>> Handle(EmptyTrashCommand request, CancellationToken cancellationToken)
        {
            var deleted = await _unitOfWork.LedgerEntryRepository.GetDeletedAsync(null, cancellationToken);
            var purged = await _purger.PurgeAsync(deleted, "Làm trống thùng rác", cancellationToken);
            return Response<PurgeResponse>.Ok(new PurgeResponse(purged));
        }
    }
}
