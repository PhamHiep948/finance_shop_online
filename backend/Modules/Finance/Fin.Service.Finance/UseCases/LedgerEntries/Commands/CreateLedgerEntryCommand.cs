// Yêu cầu thêm khoản thu / chi (Kind = INCOME / EXPENSE) với dữ liệu form.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Commands
{
    /// <summary>Yêu cầu thêm khoản thu / chi (Kind = INCOME / EXPENSE) với dữ liệu form.</summary>
    public sealed class CreateLedgerEntryCommand : IRequest<Response<LedgerEntryResponse>>
    {
        public string Kind { get; set; } = string.Empty;
        public LedgerEntryRequest Payload { get; set; } = new();
    }
}
