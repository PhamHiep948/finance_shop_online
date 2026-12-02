// Kiểm tra dữ liệu khi sửa shop: tên (nếu đổi) 1–150 ký tự, màu dạng #RRGGBB, mã shop Etsy là số.
using FluentValidation;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.UseCases.Shops.Commands;

namespace Fin.Service.Finance.UseCases.Shops.Validators
{
    /// <summary>Tên (nếu gửi) có 1–150 ký tự; màu (nếu có) dạng #RRGGBB; mã shop Etsy (nếu có) chỉ gồm chữ số.</summary>
    public sealed class UpdateShopValidator : AbstractValidator<UpdateShopCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public UpdateShopValidator()
        {
            RuleFor(x => x.Name)
                .Must(name => name is null || name.Trim().Length is > 0 and <= FinanceConstants.NameMaxLength)
                .WithMessage("Tên shop phải có từ 1 đến 150 ký tự.");
            RuleFor(x => x.Color).Must(ShopRules.IsValidColor).WithMessage("Màu phải có dạng #RRGGBB.");
            RuleFor(x => x.EtsyShopId).Must(ShopRules.IsValidEtsyShopId).WithMessage("Mã shop Etsy chỉ gồm chữ số.");
        }
    }
}
