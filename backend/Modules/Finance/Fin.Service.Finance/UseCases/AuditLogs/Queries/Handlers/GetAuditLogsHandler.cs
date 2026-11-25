// Handler xử lý: tìm lịch sử chỉnh sửa theo trang.
using System.Text.Json;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Constants;
using MediatR;

namespace Fin.Service.Finance.UseCases.AuditLogs.Queries.Handlers
{
    /// <summary>Handler MediatR: tìm lịch sử chỉnh sửa theo trang.</summary>
    public sealed class GetAuditLogsHandler : IRequestHandler<GetAuditLogsQuery, Response<PagedResult<AuditLogResponse>>>
    {
        private const int DefaultPageSize = 30;

        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetAuditLogsHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Tìm lịch sử chỉnh sửa theo trang.
        /// Chuẩn hóa trang (≥ 1) và cỡ trang (mặc định 30, tối đa 100) → tìm → đổi cột changes từ chuỗi JSON thành JSON.
        /// </summary>
        public async Task<Response<PagedResult<AuditLogResponse>>> Handle(GetAuditLogsQuery request, CancellationToken cancellationToken)
        {
            var search = request.Search;
            search.Page = Math.Max(1, search.Page);
            search.PageSize = Math.Clamp(search.PageSize <= 0 ? DefaultPageSize : search.PageSize, 1, FinanceConstants.MaxPageSize);

            var (logs, total) = await _unitOfWork.AuditLogRepository.SearchAsync(search, cancellationToken);
            var items = logs.Select(log => new AuditLogResponse
            {
                Id = log.Id,
                EntityType = log.EntityType,
                EntityId = log.EntityId,
                Action = log.Action,
                Label = log.Label,
                Detail = log.Detail,
                Changes = ParseChanges(log.Changes),
                CreatedAt = log.CreatedAt,
            }).ToList();
            return Response<PagedResult<AuditLogResponse>>.Ok(new PagedResult<AuditLogResponse>(items, search.Page, search.PageSize, total));
        }

        /// <summary>Đọc chuỗi JSON các trường đã đổi; rỗng hoặc JSON lỗi thì null.</summary>
        private static JsonElement? ParseChanges(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            try
            {
                using var doc = JsonDocument.Parse(json);
                return doc.RootElement.Clone();
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
