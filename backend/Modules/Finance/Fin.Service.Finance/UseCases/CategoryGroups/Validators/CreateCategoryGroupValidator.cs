// Kiểm tra dữ liệu: tên nhóm mới phải có 1–150 ký tự.
using FluentValidation;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.UseCases.CategoryGroups.Commands;

namespace Fin.Service.Finance.UseCases.CategoryGroups.Validators
{
    /// <summary>Tên nhóm mới phải có 1–150 ký tự.</summary>
    public sealed class CreateCategoryGroupValidator : AbstractValidator<CreateCategoryGroupCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public CreateCategoryGroupValidator()
        {
            RuleFor(x => x.Name)
                .Must(name => (name ?? string.Empty).Trim().Length is > 0 and <= FinanceConstants.NameMaxLength)
                .WithMessage("Tên nhóm phải có từ 1 đến 150 ký tự.");
        }
    }
}
