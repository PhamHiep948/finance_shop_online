// Kiểm tra dữ liệu: trạng thái đơn mới phải có tên 1–150 ký tự và màu dạng #RRGGBB.
using FluentValidation;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.UseCases.OrderStatuses.Commands;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Validators
{
    /// <summary>Tên trạng thái mới có 1–150 ký tự; màu (nếu có) dạng #RRGGBB.</summary>
    public sealed class CreateOrderStatusValidator : AbstractValidator<CreateOrderStatusCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public CreateOrderStatusValidator()
        {
            RuleFor(x => x.Name)
                .Must(name => (name ?? string.Empty).Trim().Length is > 0 and <= FinanceConstants.NameMaxLength)
                .WithMessage("Tên trạng thái phải có từ 1 đến 150 ký tự.");
            RuleFor(x => x.Color)
                .Must(OrderStatusRules.IsValidColor)
                .WithMessage("Màu phải có dạng #RRGGBB.");
        }
    }
}
