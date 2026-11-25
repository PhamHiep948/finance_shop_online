// Kiểm tra dữ liệu: khi sửa nhóm, tên là tùy chọn (tick chọn loại chỉ gửi danh sách id); có gửi tên thì phải có 1–150 ký tự.
using FluentValidation;
using Fin.Service.Finance.Constants;
using Fin.Service.Finance.UseCases.CategoryGroups.Commands;

namespace Fin.Service.Finance.UseCases.CategoryGroups.Validators
{
    /// <summary>
    /// Khi sửa nhóm, tên là tùy chọn (tick chọn loại chỉ gửi danh sách id); có gửi tên thì phải có 1–150 ký tự.
    /// </summary>
    public sealed class UpdateCategoryGroupValidator : AbstractValidator<UpdateCategoryGroupCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public UpdateCategoryGroupValidator()
        {
            RuleFor(x => x.Name)
                .Must(name => name!.Trim().Length is > 0 and <= FinanceConstants.NameMaxLength)
                .When(x => x.Name is not null)
                .WithMessage("Tên nhóm phải có từ 1 đến 150 ký tự.");
        }
    }
}
