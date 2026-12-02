// Handler xử lý: sửa tên / màu / đặt làm mặc định của trạng thái đơn.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Commands.Handlers
{
    /// <summary>Handler MediatR: sửa tên / màu / đặt làm mặc định của trạng thái đơn.</summary>
    public sealed class UpdateOrderStatusHandler : IRequestHandler<UpdateOrderStatusCommand, Response<OrderStatusResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public UpdateOrderStatusHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Sửa trạng thái đơn: có tên mới thì kiểm tra trùng rồi đổi; có màu thì đổi màu; đặt làm mặc định thì bỏ cờ mặc
        /// định của các trạng thái khác. Không bỏ cờ mặc định trực tiếp được (phải chọn trạng thái khác làm mặc định), để
        /// đơn mới luôn có trạng thái. Đổi tên / màu chỉ đổi cách hiển thị, các đơn vẫn giữ trạng thái này.
        /// </summary>
        public async Task<Response<OrderStatusResponse>> Handle(UpdateOrderStatusCommand request, CancellationToken cancellationToken)
        {
            var all = await _unitOfWork.OrderStatusRepository.GetAllAsync(cancellationToken);
            var status = all.FirstOrDefault(x => x.Id == request.Id);
            if (status is null)
            {
                return Response<OrderStatusResponse>.Fail(ErrorCodeEnum.STS_ERR_001);
            }

            if (request.Name is not null)
            {
                var name = request.Name.Trim();
                if (await _unitOfWork.OrderStatusRepository.NameExistsAsync(name, status.Id, cancellationToken))
                {
                    return Response<OrderStatusResponse>.Fail(ErrorCodeEnum.STS_ERR_002, $"Trạng thái \"{name}\" đã tồn tại.");
                }
                status.Name = name;
            }
            if (request.Color is not null)
            {
                status.Color = OrderStatusRules.NormalizeColor(request.Color);
            }
            if (request.IsDefault == true)
            {
                all.ForEach(x => x.IsDefault = x.Id == status.Id);
            }

            await _unitOfWork.CommitAsync(cancellationToken);
            return Response<OrderStatusResponse>.Ok(new OrderStatusResponse
            {
                Id = status.Id, Name = status.Name, Color = status.Color, IsDefault = status.IsDefault,
            });
        }
    }
}
