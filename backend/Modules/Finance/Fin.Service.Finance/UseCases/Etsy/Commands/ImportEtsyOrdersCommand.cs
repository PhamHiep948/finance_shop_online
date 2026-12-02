// Yêu cầu nhập các đơn Etsy đã chọn thành khoản thu.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands
{
    /// <summary>Yêu cầu nhập các đơn Etsy đã chọn thành khoản thu.</summary>
    public sealed class ImportEtsyOrdersCommand : IRequest<Response<EtsyImportResponse>>
    {
        /// <summary>Shop của các đơn.</summary>
        public long ShopId { get; set; }
        public List<EtsyOrderDto> Orders { get; set; } = [];
    }
}
