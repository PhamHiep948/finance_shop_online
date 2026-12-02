// Yêu cầu ngắt kết nối tài khoản Etsy.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands
{
    /// <summary>Yêu cầu ngắt kết nối tài khoản Etsy.</summary>
    public sealed class DisconnectEtsyCommand : IRequest<Response<bool>>
    {
        /// <summary>Shop cần ngắt kết nối.</summary>
        public long ShopId { get; set; }
    }
}
