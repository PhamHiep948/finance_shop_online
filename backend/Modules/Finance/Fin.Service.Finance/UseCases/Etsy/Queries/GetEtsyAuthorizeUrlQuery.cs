// Yêu cầu lấy địa chỉ trang đăng nhập Etsy.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Queries
{
    /// <summary>Yêu cầu lấy địa chỉ trang đăng nhập Etsy.</summary>
    public sealed class GetEtsyAuthorizeUrlQuery : IRequest<Response<string>>
    {
        /// <summary>Shop cần kết nối.</summary>
        public long ShopId { get; set; }
    }
}
