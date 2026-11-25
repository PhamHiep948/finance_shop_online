// Handler xử lý: danh sách thùng rác. Trước đó xóa hẳn các khoản đã quá hạn, để khoản hết hạn biến mất ngay khi có người mở thùng
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Trash.Queries.Handlers
{
    /// <summary>
    /// Handler MediatR: danh sách thùng rác. Trước đó xóa hẳn các khoản đã quá hạn, để khoản hết hạn biến mất ngay khi có người mở thùng
    /// </summary>
    public sealed class GetTrashHandler : IRequestHandler<GetTrashQuery, Response<TrashResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly TrashPurger _purger;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetTrashHandler(IFinanceUnitOfWork unitOfWork, TrashPurger purger)
        {
            _unitOfWork = unitOfWork;
            _purger = purger;
        }

        /// <summary>
        /// Danh sách thùng rác. Trước đó xóa hẳn các khoản đã quá hạn, để khoản hết hạn biến mất ngay khi có người mở thùng
        /// rác, kể cả khi app đã chạy liên tục nhiều tuần.
        /// </summary>
        public async Task<Response<TrashResponse>> Handle(GetTrashQuery request, CancellationToken cancellationToken)
        {
            await _purger.PurgeExpiredAsync(cancellationToken);
            return Response<TrashResponse>.Ok(new TrashResponse
            {
                RetentionDays = FinanceConstants.TrashRetentionDays,
                Items = await _unitOfWork.LedgerEntryRepository.GetDeletedResponsesAsync(cancellationToken),
            });
        }
    }
}
