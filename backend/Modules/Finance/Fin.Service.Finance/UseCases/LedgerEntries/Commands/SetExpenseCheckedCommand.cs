// Yêu cầu đánh dấu / bỏ đánh dấu "Đã kiểm tra" của một khoản chi.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Commands
{
    /// <summary>Yêu cầu đặt trạng thái kiểm tra của khoản chi `ExpenseId`: `Checked` = true là đã kiểm tra, false là bỏ kiểm tra.</summary>
    public sealed class SetExpenseCheckedCommand : IRequest<Response<LedgerEntryResponse>>
    {
        public long ExpenseId { get; set; }
        public bool Checked { get; set; }
    }
}
