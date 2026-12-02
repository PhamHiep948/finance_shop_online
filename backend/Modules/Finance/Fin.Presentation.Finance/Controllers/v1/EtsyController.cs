// API /api/v1/etsy: kết nối Etsy từng shop, lấy / nhập đơn, sản phẩm, doanh số, phí quảng cáo (theo ?shopId=), đồng bộ tự động.
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.Etsy.Commands;
using Fin.Service.Finance.UseCases.Etsy.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>
    /// Kết nối Etsy, lấy / nhập đơn, sản phẩm, doanh số, phí quảng cáo của một shop (tham số shopId = id shop trong app);
    /// đồng bộ tự động chạy cho mọi shop đã kết nối.
    /// </summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/etsy")]
    public sealed class EtsyController : BaseApiController
    {
        /// <summary>Trang Khoản thu của frontend, nơi quay về sau khi đăng nhập Etsy.</summary>
        private const string IncomesPage = "/#/incomes";

        /// <summary>GET /etsy/status?shopId: trạng thái key và kết nối của shop.</summary>
        [HttpGet("status")]
        public async Task<IActionResult> GetStatusAsync([FromQuery] long shopId) => Ok(await Mediator.Send(new GetEtsyStatusQuery { ShopId = shopId }));

        /// <summary>
        /// GET /etsy/connect?shopId: trình duyệt tự mở (là link, không phải fetch) nên trả chuyển hướng sang trang đăng nhập
        /// Etsy; shop không còn thì quay về trang Khoản thu với ?etsy=error.
        /// </summary>
        [HttpGet("connect")]
        public async Task<IActionResult> ConnectAsync([FromQuery] long shopId)
        {
            var result = await Mediator.Send(new GetEtsyAuthorizeUrlQuery { ShopId = shopId });
            return Redirect(result.Succeeded ? result.Data! : $"{IncomesPage}?etsy=error");
        }

        /// <summary>
        /// GET /etsy/callback: Etsy gọi về sau khi người dùng đồng ý / từ chối. Có lỗi thì về trang Khoản thu với ?etsy=error;
        /// không thì hoàn tất đăng nhập (state cho biết shop nào) rồi về với ?etsy=connected&amp;shop=id shop.
        /// </summary>
        [HttpGet("callback")]
        public async Task<IActionResult> CallbackAsync([FromQuery] string? code, [FromQuery] string? state, [FromQuery] string? error)
        {
            if (!string.IsNullOrEmpty(error))
            {
                return Redirect($"{IncomesPage}?etsy=error");
            }

            var result = await Mediator.Send(new CompleteEtsyAuthorizationCommand { Code = code ?? string.Empty, State = state ?? string.Empty });
            return Redirect($"{IncomesPage}?etsy=connected&shop={result.Data}");
        }

        /// <summary>POST /etsy/disconnect?shopId: ngắt kết nối shop.</summary>
        [HttpPost("disconnect")]
        public async Task<IActionResult> DisconnectAsync([FromQuery] long shopId) => Ok(await Mediator.Send(new DisconnectEtsyCommand { ShopId = shopId }));

        /// <summary>GET /etsy/orders?shopId&amp;from&amp;to: đơn đã thanh toán trong khoảng ngày (xem trước khi nhập).</summary>
        [HttpGet("orders")]
        public async Task<IActionResult> GetOrdersAsync([FromQuery] long shopId, [FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetEtsyOrdersQuery { ShopId = shopId, From = from, To = to }));

        /// <summary>POST /etsy/import: nhập các đơn đã chọn thành khoản thu của shop.</summary>
        [HttpPost("import")]
        public async Task<IActionResult> ImportAsync(EtsyImportRequest request) =>
            Ok(await Mediator.Send(new ImportEtsyOrdersCommand { ShopId = request.ShopId, Orders = request.Orders ?? [] }));

        /// <summary>GET /etsy/listings?shopId: sản phẩm của shop.</summary>
        [HttpGet("listings")]
        public async Task<IActionResult> GetListingsAsync([FromQuery] long shopId) => Ok(await Mediator.Send(new GetEtsyListingsQuery { ShopId = shopId }));

        /// <summary>GET /etsy/listings/views?shopId&amp;from&amp;to: lượt xem / yêu thích trong khoảng ngày.</summary>
        [HttpGet("listings/views")]
        public async Task<IActionResult> GetListingViewsAsync([FromQuery] long shopId, [FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetEtsyListingViewsQuery { ShopId = shopId, From = from, To = to }));

        /// <summary>GET /etsy/sales?shopId&amp;from&amp;to: doanh số trong khoảng ngày.</summary>
        [HttpGet("sales")]
        public async Task<IActionResult> GetSalesAsync([FromQuery] long shopId, [FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetEtsySalesQuery { ShopId = shopId, From = from, To = to }));

        /// <summary>POST /etsy/fees/sync?shopId&amp;from&amp;to: cập nhật ngay khoản chi quảng cáo của shop theo Etsy.</summary>
        [HttpPost("fees/sync")]
        public async Task<IActionResult> SyncAdsAsync([FromQuery] long shopId, [FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new SyncEtsyAdsCommand { ShopId = shopId, From = from, To = to }));

        /// <summary>POST /etsy/refresh: xóa dữ liệu Etsy giữ tạm của mọi shop (nút "Làm mới").</summary>
        [HttpPost("refresh")]
        public async Task<IActionResult> RefreshAsync() => Ok(await Mediator.Send(new RefreshEtsyDataCommand()));

        /// <summary>GET /etsy/fees?shopId&amp;from&amp;to: phí quảng cáo theo tháng và theo khoảng ngày.</summary>
        [HttpGet("fees")]
        public async Task<IActionResult> GetFeesAsync([FromQuery] long shopId, [FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetEtsyFeesQuery { ShopId = shopId, From = from, To = to }));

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
