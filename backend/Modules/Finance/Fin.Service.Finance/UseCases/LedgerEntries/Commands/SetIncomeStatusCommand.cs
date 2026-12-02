// Yêu cầu đổi trạng thái của một khoản thu (đơn).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Commands
{
    /// <summary>Yêu cầu đổi trạng thái của khoản thu `IncomeId` sang trạng thái `StatusId`.</summary>
    public sealed class SetIncomeStatusCommand : IRequest<Response<LedgerEntryResponse>>
    {
        public long IncomeId { get; set; }
        public long StatusId { get; set; }
    }
}
