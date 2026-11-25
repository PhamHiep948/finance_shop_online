// Kiểm tra dữ liệu: dữ liệu sửa khoản: kiểm tra theo LedgerEntryRequestValidator.
using FluentValidation;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Validators
{
    /// <summary>Dữ liệu sửa khoản: kiểm tra theo LedgerEntryRequestValidator.</summary>
    public sealed class UpdateLedgerEntryValidator : AbstractValidator<UpdateLedgerEntryCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public UpdateLedgerEntryValidator()
        {
            RuleFor(x => x.Payload).SetValidator(new LedgerEntryRequestValidator());
        }
    }
}
