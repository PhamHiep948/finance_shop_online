// Yêu cầu hoàn tất đăng nhập Etsy với code và state Etsy gửi về.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands
{
    /// <summary>Yêu cầu hoàn tất đăng nhập Etsy với code và state Etsy gửi về; kết quả là id shop vừa kết nối.</summary>
    public sealed class CompleteEtsyAuthorizationCommand : IRequest<Response<long>>
    {
        public string Code { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
    }
}
