// Handler xử lý: lấy mọi trạng thái đơn kèm số đơn đang dùng.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Queries.Handlers
{
    /// <summary>Handler MediatR: lấy mọi trạng thái đơn kèm số đơn đang dùng.</summary>
    public sealed class GetOrderStatusesHandler : IRequestHandler<GetOrderStatusesQuery, Response<List<OrderStatusResponse>>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetOrderStatusesHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Lấy mọi trạng thái đơn theo thứ tự tạo, kèm số đơn đang dùng.</summary>
        public async Task<Response<List<OrderStatusResponse>>> Handle(GetOrderStatusesQuery request, CancellationToken cancellationToken)
        {
            return Response<List<OrderStatusResponse>>.Ok(await _unitOfWork.OrderStatusRepository.GetListAsync(cancellationToken));
        }
    }
}
