// Yêu cầu lấy một khoản thu / chi theo id.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Queries
{
    /// <summary>Yêu cầu lấy một khoản thu / chi theo id.</summary>
    public sealed class GetLedgerEntryByIdQuery : IRequest<Response<LedgerEntryResponse>>
    {
        public string Kind { get; set; } = string.Empty;
        public long Id { get; set; }
    }
}
