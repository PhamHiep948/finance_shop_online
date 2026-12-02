// Handler xử lý: thêm trạng thái đơn.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Commands.Handlers
{
    /// <summary>Handler MediatR: thêm trạng thái đơn.</summary>
    public sealed class CreateOrderStatusHandler : IRequestHandler<CreateOrderStatusCommand, Response<OrderStatusResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public CreateOrderStatusHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Thêm trạng thái đơn.
        /// Luồng: kiểm tra trùng tên → thêm trạng thái (trạng thái đầu tiên luôn là mặc định; đặt làm mặc định thì bỏ cờ
        /// mặc định của các trạng thái khác, để luôn chỉ có một) → lưu.
        /// </summary>
        public async Task<Response<OrderStatusResponse>> Handle(CreateOrderStatusCommand request, CancellationToken cancellationToken)
        {
            var name = request.Name!.Trim();
            if (await _unitOfWork.OrderStatusRepository.NameExistsAsync(name, null, cancellationToken))
            {
                return Response<OrderStatusResponse>.Fail(ErrorCodeEnum.STS_ERR_002, $"Trạng thái \"{name}\" đã tồn tại.");
            }

            var others = await _unitOfWork.OrderStatusRepository.GetAllAsync(cancellationToken);
            var status = new OrderStatus
            {
                Name = name,
                Color = OrderStatusRules.NormalizeColor(request.Color),
                IsDefault = request.IsDefault || others.Count == 0,
            };
            if (status.IsDefault)
            {
                others.ForEach(x => x.IsDefault = false);
            }
            _unitOfWork.OrderStatusRepository.Add(status);
            await _unitOfWork.CommitAsync(cancellationToken);

            return Response<OrderStatusResponse>.Ok(new OrderStatusResponse
            {
                Id = status.Id, Name = status.Name, Color = status.Color, IsDefault = status.IsDefault,
            });
        }
    }
}
