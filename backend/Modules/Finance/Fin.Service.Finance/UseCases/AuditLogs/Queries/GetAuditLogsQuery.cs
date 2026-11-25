// Yêu cầu tìm lịch sử chỉnh sửa theo bộ lọc.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.AuditLogs.Queries
{
    /// <summary>Yêu cầu tìm lịch sử chỉnh sửa theo bộ lọc.</summary>
    public sealed class GetAuditLogsQuery : IRequest<Response<PagedResult<AuditLogResponse>>>
    {
        public AuditLogSearchRequest Search { get; set; } = new();
    }
}
