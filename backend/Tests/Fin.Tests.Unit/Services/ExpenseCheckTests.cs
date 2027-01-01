// Test "Đã kiểm tra" của khoản chi: mục còn thiếu, đánh dấu / bỏ kiểm tra, khoản đã kiểm tra bị khóa sửa / xóa / chứng từ.
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Model.Dto.Finance.Requests;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.UseCases.Attachments.Commands;
using Fin.Service.Finance.UseCases.Attachments.Commands.Handlers;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands.Handlers;
using Fin.Tests.Unit.Support;

namespace Fin.Tests.Unit.Services
{
    /// <summary>
    /// Kiểm tra bước "Đã kiểm tra" của khoản chi: chỉ đánh dấu được khi đủ nội dung, loại chi, số tiền, bên nhận, phạm vi,
    /// ID hóa đơn và file hóa đơn; đã kiểm tra thì không sửa, xóa, đổi chứng từ hay đổi tiền xưởng / ship được cho đến khi bỏ
    /// kiểm tra.
    /// </summary>
    public sealed class ExpenseCheckTests
    {
        private static readonly FixedTimeProvider Today = new(new DateTime(2026, 12, 20, 10, 0, 0));
        private readonly InMemoryFinanceUnitOfWork _unitOfWork = new InMemoryFinanceUnitOfWork().WithCategory(CategoryKinds.Expense, "Hộp quà");

        /// <summary>Khóa sổ theo quý đang bật hoặc tắt (mặc định tắt).</summary>
        private static PeriodLockPolicy Lock(bool enabled = false) =>
            new(new StaticOptionsMonitor<PeriodLockOptions>(new PeriodLockOptions { Enabled = enabled, Period = "Quarter", GraceDays = 1 }), Today);

        /// <summary>Id loại chi "Hộp quà" trong dữ liệu giả.</summary>
        private long CategoryId => _unitOfWork.Categories.Single().Id;

        /// <summary>Một khoản chi đủ mọi mục bắt buộc (có 1 file hóa đơn); `change` sửa bớt để thử trường hợp thiếu.</summary>
        private LedgerEntry Expense(Action<LedgerEntry>? change = null, string date = "2026-12-10")
        {
            var entry = new LedgerEntry
            {
                Kind = LedgerKinds.Expense, Date = DateOnly.Parse(date), Description = "Hộp quà", CategoryId = CategoryId,
                Amount = 30m, AmountAfterTax = 30m, CurrencyCode = "EUR", Payee = "Xưởng A", OriginScope = "DOM",
                Details = new LedgerDetails { InvoiceId = "INV-1" },
                Attachments = [new Attachment { OriginalName = "hoa-don.pdf", StoredName = "x.pdf" }],
            };
            change?.Invoke(entry);
            _unitOfWork.WithEntry(entry);
            return entry;
        }

        /// <summary>Gọi handler đánh dấu / bỏ kiểm tra.</summary>
        private Task<Fin.Infrastructure.Shared.Wrappers.Response<Fin.Model.Dto.Finance.Responses.LedgerEntryResponse>> SetChecked(long id, bool value) =>
            new SetExpenseCheckedHandler(_unitOfWork, new AuditTrail(_unitOfWork), Today)
                .Handle(new SetExpenseCheckedCommand { ExpenseId = id, Checked = value }, CancellationToken.None);

        /// <summary>Khoản chi trống báo thiếu mọi mục theo đúng thứ tự; khoản chi đủ thì không thiếu gì; khoản thu không có bước kiểm tra.</summary>
        [Fact]
        public void Missing_lists_every_required_item_and_ignores_incomes()
        {
            var blank = new LedgerEntry { Kind = LedgerKinds.Expense };
            Assert.Equal(
                [ExpenseCheck.Description, ExpenseCheck.Category, ExpenseCheck.Amount, ExpenseCheck.Payee, ExpenseCheck.OriginScope, ExpenseCheck.InvoiceId, ExpenseCheck.InvoiceFile],
                ExpenseCheck.Missing(blank, 0));
            Assert.Empty(ExpenseCheck.Missing(Expense(), 1));
            Assert.Empty(ExpenseCheck.Missing(new LedgerEntry { Kind = LedgerKinds.Income }, 0));
        }

        /// <summary>Thiếu file hóa đơn và bên nhận thì không đánh dấu được, câu báo lỗi nêu đúng các mục còn thiếu.</summary>
        [Fact]
        public async Task Cannot_check_an_expense_with_missing_items()
        {
            var entry = Expense(e => { e.Attachments.Clear(); e.Payee = " "; });

            var result = await SetChecked(entry.Id, true);

            Assert.False(result.Succeeded);
            Assert.Equal(nameof(ErrorCodeEnum.LED_ERR_005), result.ErrorCode);
            Assert.Contains("Bên nhận, File hóa đơn", result.Message);
            Assert.Null(entry.CheckedAt);
        }

        /// <summary>Khoản chi đủ thông tin thì đánh dấu được (kể cả khi kỳ đã khóa sổ) và ghi vào lịch sử; bỏ kiểm tra cũng ghi lịch sử.</summary>
        [Fact]
        public async Task Complete_expense_can_be_checked_and_unchecked_with_history()
        {
            var entry = Expense(date: "2025-01-05");

            var checkedResult = await SetChecked(entry.Id, true);
            Assert.True(checkedResult.Succeeded);
            Assert.Equal(Today.GetLocalNow().DateTime, checkedResult.Data!.CheckedAt);

            var cleared = await SetChecked(entry.Id, false);
            Assert.True(cleared.Succeeded);
            Assert.Null(entry.CheckedAt);
            Assert.Equal(["Đánh dấu đã kiểm tra", "Bỏ kiểm tra"], _unitOfWork.AuditLogs.Select(x => x.Detail));
        }

        /// <summary>Khoản chi đã kiểm tra không sửa được; bỏ kiểm tra rồi thì sửa được.</summary>
        [Fact]
        public async Task Checked_expense_cannot_be_edited_until_unchecked()
        {
            var entry = Expense(e => e.CheckedAt = Today.GetLocalNow().DateTime);
            var handler = new UpdateLedgerEntryHandler(_unitOfWork, Lock(), new AuditTrail(_unitOfWork));
            var command = new UpdateLedgerEntryCommand
            {
                Kind = LedgerKinds.Expense, Id = entry.Id,
                Payload = new LedgerEntryRequest { Date = "2026-12-10", Description = "Hộp quà lớn", Amount = 45m, CategoryId = CategoryId, CurrencyCode = "EUR" },
            };

            var blocked = await handler.Handle(command, CancellationToken.None);
            Assert.Equal(nameof(ErrorCodeEnum.LED_ERR_004), blocked.ErrorCode);
            Assert.Equal(30m, entry.Amount);

            await SetChecked(entry.Id, false);
            var edited = await handler.Handle(command, CancellationToken.None);
            Assert.True(edited.Succeeded);
            Assert.Equal(45m, entry.Amount);
        }

        /// <summary>Khoản chi đã kiểm tra không xóa được, không thêm chứng từ được.</summary>
        [Fact]
        public async Task Checked_expense_cannot_be_deleted_or_get_new_attachments()
        {
            var entry = Expense(e => e.CheckedAt = Today.GetLocalNow().DateTime);

            var deleted = await new DeleteLedgerEntryHandler(_unitOfWork, Lock(), new AuditTrail(_unitOfWork), Today)
                .Handle(new DeleteLedgerEntryCommand { Kind = LedgerKinds.Expense, Id = entry.Id }, CancellationToken.None);
            var uploaded = await new UploadAttachmentsHandler(_unitOfWork, null!, Lock(), new AuditTrail(_unitOfWork))
                .Handle(new UploadAttachmentsCommand { Kind = LedgerKinds.Expense, EntryId = entry.Id }, CancellationToken.None);

            Assert.Equal(nameof(ErrorCodeEnum.LED_ERR_004), deleted.ErrorCode);
            Assert.Equal(nameof(ErrorCodeEnum.LED_ERR_004), uploaded.ErrorCode);
            Assert.False(entry.IsDeleted);
        }

        /// <summary>Xóa khoản thu thì tiền xưởng / ship đã kiểm tra của nó được giữ lại, không vào thùng rác theo.</summary>
        [Fact]
        public async Task Deleting_an_income_keeps_its_checked_cost()
        {
            var income = new LedgerEntry { Kind = LedgerKinds.Income, Date = new DateOnly(2026, 12, 10), Description = "Lily", Amount = 50m, AmountAfterTax = 50m };
            _unitOfWork.WithEntry(income);
            var cost = Expense(e => { e.LinkedIncomeId = income.Id; e.Source = EntrySources.LinkedCost; e.CheckedAt = Today.GetLocalNow().DateTime; });

            var result = await new DeleteLedgerEntryHandler(_unitOfWork, Lock(), new AuditTrail(_unitOfWork), Today)
                .Handle(new DeleteLedgerEntryCommand { Kind = LedgerKinds.Income, Id = income.Id }, CancellationToken.None);

            Assert.True(result.Succeeded);
            Assert.True(income.IsDeleted);
            Assert.False(cost.IsDeleted);
        }

        /// <summary>
        /// Tiền xưởng / ship đã kiểm tra: lưu lại form khoản thu mà không đổi gì thì vẫn được; đổi số tiền hoặc bỏ (số tiền 0)
        /// thì báo khóa.
        /// </summary>
        [Fact]
        public async Task Checked_linked_cost_only_accepts_unchanged_values()
        {
            var income = new LedgerEntry { Kind = LedgerKinds.Income, Date = new DateOnly(2026, 12, 10), Description = "Lily", Amount = 50m, AmountAfterTax = 50m };
            _unitOfWork.WithEntry(income);
            var cost = Expense(e => { e.LinkedIncomeId = income.Id; e.Source = EntrySources.LinkedCost; e.CheckedAt = Today.GetLocalNow().DateTime; });
            var handler = new SetIncomeCostHandler(_unitOfWork, Lock(), new AuditTrail(_unitOfWork), Today);
            IncomeCostRequest Payload(decimal amount) => new()
            {
                Amount = amount, TaxPercent = 0m, CurrencyCode = "EUR", InvoiceId = "INV-1", Date = "2026-12-10",
                Payee = "Xưởng A", OriginScope = "DOM", CategoryId = CategoryId,
            };

            var same = await handler.Handle(new SetIncomeCostCommand { IncomeId = income.Id, Payload = Payload(30m) }, CancellationToken.None);
            var changed = await handler.Handle(new SetIncomeCostCommand { IncomeId = income.Id, Payload = Payload(35m) }, CancellationToken.None);
            var removed = await handler.Handle(new SetIncomeCostCommand { IncomeId = income.Id, Payload = Payload(0m) }, CancellationToken.None);

            Assert.True(same.Succeeded);
            Assert.Equal(nameof(ErrorCodeEnum.LED_ERR_004), changed.ErrorCode);
            Assert.Equal(nameof(ErrorCodeEnum.LED_ERR_004), removed.ErrorCode);
            Assert.Equal(30m, cost.AmountAfterTax);
            Assert.False(cost.IsDeleted);
        }
    }
}
