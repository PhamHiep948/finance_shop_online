// API /api/v1/audit: xem lịch sử chỉnh sửa.
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.AuditLogs.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Xem lịch sử chỉnh sửa.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/audit")]
    public sealed class AuditController : BaseApiController
    {
        /// <summary>GET /audit: tìm lịch sử theo bộ lọc trên địa chỉ, trả theo trang.</summary>
        [HttpGet]
        public async Task<IActionResult> SearchAsync([FromQuery] AuditLogSearchRequest request) =>
            Ok(await Mediator.Send(new GetAuditLogsQuery { Search = request }));
    }
}
