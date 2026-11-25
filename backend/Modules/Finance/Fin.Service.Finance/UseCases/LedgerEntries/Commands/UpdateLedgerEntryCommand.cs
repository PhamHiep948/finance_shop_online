// Yêu cầu sửa một khoản thu / chi với dữ liệu form.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Commands
{
    /// <summary>Yêu cầu sửa một khoản thu / chi với dữ liệu form.</summary>
    public sealed class UpdateLedgerEntryCommand : IRequest<Response<LedgerEntryResponse>>
    {
        public string Kind { get; set; } = string.Empty;
        public long Id { get; set; }
        public LedgerEntryRequest Payload { get; set; } = new();
    }
}
