// Test trạng thái đơn tự chọn: đơn mới nhận trạng thái mặc định, đổi trạng thái, chỉ một trạng thái mặc định, xóa trạng thái.
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands.Handlers;
using Fin.Service.Finance.UseCases.OrderStatuses.Commands;
using Fin.Service.Finance.UseCases.OrderStatuses.Commands.Handlers;
using Fin.Tests.Unit.Support;

namespace Fin.Tests.Unit.Services
{
    /// <summary>
    /// Kiểm tra trạng thái đơn do người dùng tự tạo: đơn Etsy / đơn thêm tay nhận trạng thái mặc định, đổi được trạng thái
    /// của đơn Etsy kể cả khi đã khóa sổ, luôn chỉ có một trạng thái mặc định, xóa trạng thái thì đơn chuyển về mặc định.
    /// </summary>
    public sealed class OrderStatusTests
    {
        private static readonly FixedTimeProvider Today = new(new DateTime(2026, 10, 24, 10, 0, 0));
        private readonly InMemoryFinanceUnitOfWork _unitOfWork = new InMemoryFinanceUnitOfWork()
            .WithStatus("Hoàn thành")
            .WithStatus("Chờ xử lý", isDefault: true);

        /// <summary>Id của trạng thái có tên <paramref name="name"/> trong dữ liệu giả.</summary>
        private long StatusId(string name) => _unitOfWork.Statuses.Single(x => x.Name == name).Id;

        /// <summary>Một đơn Etsy 50 USD ngày <paramref name="date"/>.</summary>
        private static EtsyOrderDto Order(string receiptId, string date = "2026-10-12") => new()
        {
            ReceiptId = receiptId, Date = date, Description = "Lily", Quantity = 1, Currency = "USD",
            Amount = 50m, AmountAfterTax = 50m, SaleRegion = SalesValues.RegionOutsideEu, Country = "US",
        };

        /// <summary>Đơn Etsy nhập về nhận trạng thái mặc định người dùng đã chọn.</summary>
        [Fact]
        public async Task Imported_etsy_orders_get_the_default_status()
        {
            await new EtsyOrderImporter(_unitOfWork, new AuditTrail(_unitOfWork)).ImportAsync([Order("1"), Order("2")], InMemoryFinanceUnitOfWork.DefaultShopId, "test", CancellationToken.None);

            Assert.Equal(2, _unitOfWork.Entries.Count);
            Assert.All(_unitOfWork.Entries, x => Assert.Equal(StatusId("Chờ xử lý"), x.StatusId));
        }

        /// <summary>Khoản thu thêm tay không chọn trạng thái thì nhận trạng thái mặc định; khoản chi không có trạng thái.</summary>
        [Fact]
        public async Task Manual_income_gets_the_default_status_and_expense_has_none()
        {
            _unitOfWork.WithCategory(CategoryKinds.Expense, "Chi khác");
            var expenseCat = _unitOfWork.Categories.Single().Id;
            var periodLock = new PeriodLockPolicy(new StaticOptionsMonitor<PeriodLockOptions>(new PeriodLockOptions { Enabled = false }), Today);
            var handler = new CreateLedgerEntryHandler(_unitOfWork, periodLock, new AuditTrail(_unitOfWork));

            var income = await handler.Handle(new CreateLedgerEntryCommand
            {
                Kind = LedgerKinds.Income, Payload = new LedgerEntryRequest { Date = "2026-10-12", Description = "Lily", Amount = 10m },
            }, CancellationToken.None);
            var expense = await handler.Handle(new CreateLedgerEntryCommand
            {
                Kind = LedgerKinds.Expense,
                Payload = new LedgerEntryRequest { Date = "2026-10-12", Description = "Hộp", Amount = 5m, CategoryId = expenseCat, StatusId = StatusId("Hoàn thành") },
            }, CancellationToken.None);

            Assert.Equal(StatusId("Chờ xử lý"), income.Data!.StatusId);
            Assert.Null(expense.Data!.StatusId);
        }

        /// <summary>Đổi được trạng thái của đơn Etsy thuộc kỳ đã khóa sổ, và có ghi lịch sử.</summary>
        [Fact]
        public async Task Status_of_a_locked_etsy_order_can_be_changed()
        {
            await new EtsyOrderImporter(_unitOfWork, new AuditTrail(_unitOfWork)).ImportAsync([Order("1", "2025-01-05")], InMemoryFinanceUnitOfWork.DefaultShopId, "test", CancellationToken.None);
            var id = _unitOfWork.Entries.Single().Id;

            var result = await new SetIncomeStatusHandler(_unitOfWork, new AuditTrail(_unitOfWork))
                .Handle(new SetIncomeStatusCommand { IncomeId = id, StatusId = StatusId("Hoàn thành") }, CancellationToken.None);

            Assert.True(result.Succeeded);
            Assert.Equal(StatusId("Hoàn thành"), _unitOfWork.Entries.Single().StatusId);
            Assert.Contains(_unitOfWork.AuditLogs, x => x.Action == AuditActions.Update && x.EntityId == id);
        }

        /// <summary>Đặt trạng thái khác làm mặc định thì trạng thái cũ không còn là mặc định.</summary>
        [Fact]
        public async Task Only_one_status_is_default()
        {
            var created = await new CreateOrderStatusHandler(_unitOfWork)
                .Handle(new CreateOrderStatusCommand { Name = "Đã gửi", Color = "#7c3aed", IsDefault = true }, CancellationToken.None);

            Assert.True(created.Data!.IsDefault);
            Assert.Equal("#7C3AED", created.Data.Color);
            Assert.Single(_unitOfWork.Statuses, x => x.IsDefault);

            await new UpdateOrderStatusHandler(_unitOfWork)
                .Handle(new UpdateOrderStatusCommand { Id = StatusId("Hoàn thành"), IsDefault = true }, CancellationToken.None);

            Assert.Equal(StatusId("Hoàn thành"), _unitOfWork.Statuses.Single(x => x.IsDefault).Id);
        }

        /// <summary>Không xóa được trạng thái mặc định; xóa trạng thái khác thì các đơn của nó chuyển về trạng thái mặc định.</summary>
        [Fact]
        public async Task Deleting_a_status_moves_its_orders_to_the_default()
        {
            var done = StatusId("Hoàn thành");
            _unitOfWork.WithEntry(new LedgerEntry { Kind = LedgerKinds.Income, Description = "Lily", StatusId = done });
            var handler = new DeleteOrderStatusHandler(_unitOfWork);

            var blocked = await handler.Handle(new DeleteOrderStatusCommand { Id = StatusId("Chờ xử lý") }, CancellationToken.None);
            var deleted = await handler.Handle(new DeleteOrderStatusCommand { Id = done }, CancellationToken.None);

            Assert.Equal(nameof(ErrorCodeEnum.STS_ERR_003), blocked.ErrorCode);
            Assert.True(deleted.Succeeded);
            Assert.Equal(StatusId("Chờ xử lý"), _unitOfWork.Entries.Single().StatusId);
            Assert.DoesNotContain(_unitOfWork.Statuses, x => x.Id == done);
        }
    }
}
