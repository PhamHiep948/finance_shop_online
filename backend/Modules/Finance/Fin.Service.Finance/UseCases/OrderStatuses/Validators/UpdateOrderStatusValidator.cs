// Kiểm tra dữ liệu: khi sửa trạng thái đơn, tên (nếu gửi) có 1–150 ký tự, màu (nếu gửi) dạng #RRGGBB.
using FluentValidation;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.UseCases.OrderStatuses.Commands;

namespace Fin.Service.Finance.UseCases.OrderStatuses.Validators
{
    /// <summary>Có gửi tên thì tên có 1–150 ký tự; có gửi màu thì màu dạng #RRGGBB.</summary>
    public sealed class UpdateOrderStatusValidator : AbstractValidator<UpdateOrderStatusCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public UpdateOrderStatusValidator()
        {
            RuleFor(x => x.Name)
                .Must(name => name!.Trim().Length is > 0 and <= FinanceConstants.NameMaxLength)
                .When(x => x.Name is not null)
                .WithMessage("Tên trạng thái phải có từ 1 đến 150 ký tự.");
            RuleFor(x => x.Color)
                .Must(OrderStatusRules.IsValidColor)
                .WithMessage("Màu phải có dạng #RRGGBB.");
        }
    }
}
