// Yêu cầu cập nhật ngay khoản chi quảng cáo của mọi tháng mà From..To (yyyy-MM-dd) chạm tới theo Etsy.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands
{
    /// <summary>
    /// Yêu cầu cập nhật ngay khoản chi quảng cáo của mọi tháng mà From..To (yyyy-MM-dd) chạm tới theo Etsy.
    /// </summary>
    public sealed class SyncEtsyAdsCommand : IRequest<Response<EtsyAdsSyncResponse>>
    {
        /// <summary>Shop cần cập nhật phí quảng cáo.</summary>
        public long ShopId { get; set; }
        public string? From { get; set; }
        public string? To { get; set; }
    }
}
