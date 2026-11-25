// API /health: kiểm tra API còn chạy.
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers
{
    /// <summary>Kiểm tra API còn sống (không theo phiên bản API).</summary>
    [ApiController]
    [ApiVersionNeutral]
    [Route("health")]
    public sealed class HealthController : ControllerBase
    {
        /// <summary>GET /health: trả { status: "healthy" }.</summary>
        [HttpGet]
        public IActionResult Get() => Ok(new { status = "healthy" });
    }
}
