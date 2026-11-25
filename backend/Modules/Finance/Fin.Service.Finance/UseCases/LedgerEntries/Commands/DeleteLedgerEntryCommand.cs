// Yêu cầu chuyển một khoản thu / chi vào thùng rác.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Commands
{
    /// <summary>Yêu cầu chuyển một khoản thu / chi vào thùng rác.</summary>
    public sealed class DeleteLedgerEntryCommand : IRequest<Response<bool>>
    {
        public string Kind { get; set; } = string.Empty;
        public long Id { get; set; }
    }
}
