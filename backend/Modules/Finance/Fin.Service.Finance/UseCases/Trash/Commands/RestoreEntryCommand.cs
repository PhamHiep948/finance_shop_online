// Yêu cầu khôi phục một khoản từ thùng rác.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Trash.Commands
{
    /// <summary>Yêu cầu khôi phục một khoản từ thùng rác.</summary>
    public sealed class RestoreEntryCommand : IRequest<Response<LedgerEntryResponse>>
    {
        public long Id { get; set; }
    }
}
