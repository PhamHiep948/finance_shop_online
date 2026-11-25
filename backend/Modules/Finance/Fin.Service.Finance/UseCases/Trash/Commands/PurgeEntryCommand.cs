// Yêu cầu xóa hẳn một khoản trong thùng rác.
using Fin.Infrastructure.Shared.Wrappers;
using MediatR;

namespace Fin.Service.Finance.UseCases.Trash.Commands
{
    /// <summary>Yêu cầu xóa hẳn một khoản trong thùng rác.</summary>
    public sealed class PurgeEntryCommand : IRequest<Response<bool>>
    {
        public long Id { get; set; }
    }
}
