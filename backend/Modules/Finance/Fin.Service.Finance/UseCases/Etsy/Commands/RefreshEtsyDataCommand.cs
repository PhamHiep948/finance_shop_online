// Yêu cầu "Làm mới": lần đọc sau lấy thẳng từ Etsy thay vì dữ liệu giữ tạm từ lần xem trước.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Etsy.Commands
{
    /// <summary>Yêu cầu "Làm mới": lần đọc sau lấy thẳng từ Etsy thay vì dữ liệu giữ tạm từ lần xem trước.</summary>
    public sealed class RefreshEtsyDataCommand : IRequest<Response<bool>>
    {
    }
}
