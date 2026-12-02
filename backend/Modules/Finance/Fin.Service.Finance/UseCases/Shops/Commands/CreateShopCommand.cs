// Yêu cầu thêm shop.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Shops.Commands
{
    /// <summary>Yêu cầu thêm shop: tên, màu, key app Etsy (có thể điền sau), mã shop Etsy (để trống = tự lấy).</summary>
    public sealed class CreateShopCommand : IRequest<Response<ShopResponse>>
    {
        public string? Name { get; set; }
        public string? Color { get; set; }
        public string? ApiKey { get; set; }
        public string? SharedSecret { get; set; }
        public string? EtsyShopId { get; set; }
    }
}
