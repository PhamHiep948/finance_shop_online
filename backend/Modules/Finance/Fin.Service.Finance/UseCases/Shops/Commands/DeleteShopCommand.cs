// Yêu cầu xóa shop.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Shops.Commands
{
    /// <summary>Yêu cầu xóa shop `Id` (chỉ khi shop không còn khoản thu / chi nào).</summary>
    public sealed class DeleteShopCommand : IRequest<Response<bool>>
    {
        public long Id { get; set; }
    }
}
