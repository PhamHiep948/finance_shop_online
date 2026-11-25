// Kiểm tra dữ liệu: tên danh mục mới phải có 1–150 ký tự.
using FluentValidation;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.UseCases.Categories.Commands;

namespace Fin.Service.Finance.UseCases.Categories.Validators
{
    /// <summary>Tên danh mục mới phải có 1–150 ký tự.</summary>
    public sealed class CreateCategoryValidator : AbstractValidator<CreateCategoryCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public CreateCategoryValidator()
        {
            RuleFor(x => x.Name)
                .Must(name => (name ?? string.Empty).Trim().Length is > 0 and <= FinanceConstants.NameMaxLength)
                .WithMessage("Tên loại phải có từ 1 đến 150 ký tự.");
        }
    }
}
