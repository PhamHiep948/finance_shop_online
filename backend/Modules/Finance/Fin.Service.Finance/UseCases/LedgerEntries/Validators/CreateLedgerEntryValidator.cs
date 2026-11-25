// Kiểm tra dữ liệu: dữ liệu thêm khoản: kiểm tra theo LedgerEntryRequestValidator.
using FluentValidation;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;

namespace Fin.Service.Finance.UseCases.LedgerEntries.Validators
{
    /// <summary>Dữ liệu thêm khoản: kiểm tra theo LedgerEntryRequestValidator.</summary>
    public sealed class CreateLedgerEntryValidator : AbstractValidator<CreateLedgerEntryCommand>
    {
        /// <summary>Khai báo các quy tắc kiểm tra.</summary>
        public CreateLedgerEntryValidator()
        {
            RuleFor(x => x.Payload).SetValidator(new LedgerEntryRequestValidator());
        }
    }
}
