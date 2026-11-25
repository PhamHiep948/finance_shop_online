// Yêu cầu lấy danh sách khoản thu / chi theo trang và bộ lọc.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Queries
{
    /// <summary>Yêu cầu lấy danh sách khoản thu / chi theo trang và bộ lọc.</summary>
    public sealed class GetLedgerEntriesQuery : IRequest<Response<PagedResult<LedgerEntryResponse>>>
    {
        public string Kind { get; set; } = string.Empty;
        public LedgerSearchRequest Search { get; set; } = new();
    }
}
