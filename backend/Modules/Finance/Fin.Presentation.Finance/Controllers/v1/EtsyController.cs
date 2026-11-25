// API /api/v1/etsy: kết nối Etsy, lấy / nhập đơn, sản phẩm, doanh số, phí quảng cáo, đồng bộ tự động.
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.Etsy.Commands;
using Fin.Service.Finance.UseCases.Etsy.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Kết nối Etsy, lấy / nhập đơn, sản phẩm, doanh số, phí quảng cáo, đồng bộ tự động.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/etsy")]
    public sealed class EtsyController : BaseApiController
    {
        /// <summary>Trang Khoản thu của frontend, nơi quay về sau khi đăng nhập Etsy.</summary>
        private const string IncomesPage = "/#/incomes";

        /// <summary>GET /etsy/status: trạng thái key và kết nối.</summary>
        [HttpGet("status")]
        public async Task<IActionResult> GetStatusAsync() => Ok(await Mediator.Send(new GetEtsyStatusQuery()));

        /// <summary>
        /// GET /etsy/connect: trình duyệt tự mở (là link, không phải fetch) nên trả chuyển hướng sang trang đăng nhập Etsy.
        /// </summary>
        [HttpGet("connect")]
        public async Task<IActionResult> ConnectAsync()
        {
            var result = await Mediator.Send(new GetEtsyAuthorizeUrlQuery());
            return Redirect(result.Data!);
        }

        /// <summary>
        /// GET /etsy/callback: Etsy gọi về sau khi người dùng đồng ý / từ chối. Có lỗi thì về trang Khoản thu với ?etsy=error;
        /// không thì hoàn tất đăng nhập rồi về với ?etsy=connected.
        /// </summary>
        [HttpGet("callback")]
        public async Task<IActionResult> CallbackAsync([FromQuery] string? code, [FromQuery] string? state, [FromQuery] string? error)
        {
            if (!string.IsNullOrEmpty(error))
            {
                return Redirect($"{IncomesPage}?etsy=error");
            }

            await Mediator.Send(new CompleteEtsyAuthorizationCommand { Code = code ?? string.Empty, State = state ?? string.Empty });
            return Redirect($"{IncomesPage}?etsy=connected");
        }

        /// <summary>POST /etsy/disconnect: ngắt kết nối.</summary>
        [HttpPost("disconnect")]
        public async Task<IActionResult> DisconnectAsync() => Ok(await Mediator.Send(new DisconnectEtsyCommand()));

        /// <summary>GET /etsy/orders?from&amp;to: đơn đã thanh toán trong khoảng ngày (xem trước khi nhập).</summary>
        [HttpGet("orders")]
        public async Task<IActionResult> GetOrdersAsync([FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetEtsyOrdersQuery { From = from, To = to }));

        /// <summary>POST /etsy/import: nhập các đơn đã chọn thành khoản thu.</summary>
        [HttpPost("import")]
        public async Task<IActionResult> ImportAsync(EtsyImportRequest request) =>
            Ok(await Mediator.Send(new ImportEtsyOrdersCommand { Orders = request.Orders ?? [] }));

        /// <summary>GET /etsy/listings: sản phẩm của shop.</summary>
        [HttpGet("listings")]
        public async Task<IActionResult> GetListingsAsync() => Ok(await Mediator.Send(new GetEtsyListingsQuery()));

        /// <summary>GET /etsy/listings/views?from&amp;to: lượt xem / yêu thích trong khoảng ngày.</summary>
        [HttpGet("listings/views")]
        public async Task<IActionResult> GetListingViewsAsync([FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetEtsyListingViewsQuery { From = from, To = to }));

        /// <summary>GET /etsy/sales?from&amp;to: doanh số trong khoảng ngày.</summary>
        [HttpGet("sales")]
        public async Task<IActionResult> GetSalesAsync([FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetEtsySalesQuery { From = from, To = to }));

        /// <summary>POST /etsy/fees/sync?from&amp;to: cập nhật ngay khoản chi quảng cáo theo Etsy.</summary>
        [HttpPost("fees/sync")]
        public async Task<IActionResult> SyncAdsAsync([FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new SyncEtsyAdsCommand { From = from, To = to }));

        /// <summary>POST /etsy/refresh: xóa dữ liệu Etsy giữ tạm (nút "Làm mới").</summary>
        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshAsync() => Ok(await Mediator.Send(new RefreshEtsyDataCommand()));

        /// <summary>GET /etsy/fees?from&amp;to: phí quảng cáo theo tháng và theo khoảng ngày.</summary>
        [HttpGet("fees")]
        public async Task<IActionResult> GetFeesAsync([FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetEtsyFeesQuery { From = from, To = to }));

        /// <summary>GET /etsy/autosync: trạng thái đồng bộ tự động.</summary>
        [HttpGet("autosync")]
        public async Task<IActionResult> GetAutoSyncAsync() => Ok(await Mediator.Send(new GetEtsyAutoSyncQuery()));

        /// <summary>PUT /etsy/autosync: bật / tắt và đổi chu kỳ đồng bộ đơn.</summary>
        [HttpPut("autosync")]
        public async Task<IActionResult> ConfigureAutoSyncAsync(EtsyAutoSyncRequest request) =>
            Ok(await Mediator.Send(new ConfigureEtsyAutoSyncCommand { Enabled = request.Enabled, IntervalMinutes = request.IntervalMinutes }));

        /// <summary>POST /etsy/autosync/run: chạy đồng bộ đơn ngay.</summary>
        [HttpPost("autosync/run")]
        public async Task<IActionResult> RunAutoSyncAsync() => Ok(await Mediator.Send(new RunEtsyAutoSyncCommand()));
    }
}
