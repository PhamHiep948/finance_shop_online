// Yêu cầu sửa shop.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Shops.Commands
{
    /// <summary>
    /// Yêu cầu sửa shop `Id`: trường null thì giữ nguyên; ApiKey / SharedSecret để trống cũng giữ nguyên; EtsyShopId chuỗi
    /// rỗng = bỏ mã đã điền (tự lấy khi kết nối).
    /// </summary>
    public sealed class UpdateShopCommand : IRequest<Response<ShopResponse>>
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public string? Color { get; set; }
        public string? ApiKey { get; set; }
        public string? SharedSecret { get; set; }
        public string? EtsyShopId { get; set; }
    }
}
