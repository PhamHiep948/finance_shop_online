// Yêu cầu làm trống thùng rác (xóa hẳn mọi khoản trong đó).
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Trash.Commands
{
    /// <summary>Yêu cầu làm trống thùng rác (xóa hẳn mọi khoản trong đó).</summary>
    public sealed class EmptyTrashCommand : IRequest<Response<PurgeResponse>>
    {
    }
}
