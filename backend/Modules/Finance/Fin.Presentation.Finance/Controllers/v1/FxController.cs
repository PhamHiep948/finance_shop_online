// API /api/v1/fx: tỷ giá EUR → USD: tỷ giá hôm nay, tỷ giá tự nhập theo tháng / ngày, bảng và lịch tỷ giá.
using Asp.Versioning;
using Fin.Model.Dto.Finance.Requests;
using Fin.Presentation.Shared.Controllers;
using Fin.Service.Finance.UseCases.ExchangeRates.Commands;
using Fin.Service.Finance.UseCases.ExchangeRates.Queries;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Tỷ giá EUR → USD: tỷ giá hôm nay, tỷ giá tự nhập theo tháng / ngày, bảng và lịch tỷ giá.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/fx")]
    public sealed class FxController : BaseApiController
    {
        /// <summary>GET /fx: tỷ giá đang dùng hôm nay.</summary>
        [HttpGet]
        public async Task<IActionResult> GetCurrentAsync() => Ok(await Mediator.Send(new GetCurrentRateQuery()));

        /// <summary>GET /fx/monthly: mọi tỷ giá tự nhập theo tháng.</summary>
        [HttpGet("monthly")]
        public async Task<IActionResult> GetMonthlyAsync() => Ok(await Mediator.Send(new GetMonthlyRatesQuery()));

        /// <summary>GET /fx/months?from&amp;to: bảng tỷ giá theo tháng (tự nhập và ECB).</summary>
        [HttpGet("months")]
        public async Task<IActionResult> GetTableAsync([FromQuery] string? from, [FromQuery] string? to) =>
            Ok(await Mediator.Send(new GetRateTableQuery { From = from, To = to }));

        /// <summary>PUT /fx/monthly/{month}: lưu tỷ giá của tháng.</summary>
        [HttpPut("monthly/{month}")]
        public async Task<IActionResult> SetMonthlyAsync(string month, FxMonthlyRequest request) =>
            Ok(await Mediator.Send(new SetMonthlyRateCommand { Month = month, EurToUsd = request.EurToUsd }));

        /// <summary>DELETE /fx/monthly/{month}: xóa tỷ giá của tháng.</summary>
        [HttpDelete("monthly/{month}")]
        public async Task<IActionResult> DeleteMonthlyAsync(string month) =>
            Ok(await Mediator.Send(new DeleteMonthlyRateCommand { Month = month }));

        /// <summary>GET /fx/daily: mọi tỷ giá tự nhập theo ngày.</summary>
        [HttpGet("daily")]
        public async Task<IActionResult> GetDailyAsync() => Ok(await Mediator.Send(new GetDailyRatesQuery()));

        /// <summary>GET /fx/days?month: lịch tỷ giá từng ngày của tháng.</summary>
        [HttpGet("days")]
        public async Task<IActionResult> GetDayTableAsync([FromQuery] string? month) =>
            Ok(await Mediator.Send(new GetDayTableQuery { Month = month }));

        /// <summary>PUT /fx/daily/{date}: lưu tỷ giá của ngày.</summary>
        [HttpPut("daily/{date}")]
        public async Task<IActionResult> SetDailyAsync(string date, FxMonthlyRequest request) =>
            Ok(await Mediator.Send(new SetDailyRateCommand { Date = date, EurToUsd = request.EurToUsd }));

        /// <summary>DELETE /fx/daily/{date}: xóa tỷ giá của ngày.</summary>
        [HttpDelete("daily/{date}")]
        public async Task<IActionResult> DeleteDailyAsync(string date) =>
            Ok(await Mediator.Send(new DeleteDailyRateCommand { Date = date }));
    }
}
